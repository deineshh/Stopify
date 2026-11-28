import { TestBed } from '@angular/core/testing';
import { Component, inject, signal } from '@angular/core';
import { LayoutStore } from '@core/layout/layout.store';
import { LikedSongs } from '@data/services/liked-songs.service';
import { PlayerService } from '@data/services/player.service';
import { PlayerShortcuts } from './player-shortcuts';

describe('PlayerShortcuts', () => {
  function setup(options: { track?: object | null } = {}) {
    const track = signal(options.track === undefined ? { id: 't1' } : options.track);
    const player = {
      track,
      togglePlay: vi.fn(),
      next: vi.fn(),
      previous: vi.fn(),
      seekBy: vi.fn(),
      changeVolume: vi.fn(),
      toggleMute: vi.fn(),
      toggleShuffle: vi.fn(),
      cycleRepeat: vi.fn(),
    };
    const likedSongs = { toggle: vi.fn() };
    const layout = { toggleRightPanel: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        { provide: PlayerService, useValue: player },
        { provide: LikedSongs, useValue: likedSongs },
        { provide: LayoutStore, useValue: layout },
      ],
    });
    const shortcuts = TestBed.inject(PlayerShortcuts);
    const press = (init: KeyboardEventInit, target: HTMLElement = document.body) => {
      const event = new KeyboardEvent('keydown', { bubbles: true, cancelable: true, ...init });
      Object.defineProperty(event, 'target', { value: target });
      shortcuts.handle(event);
      return { handled: event.defaultPrevented, prevented: event.defaultPrevented };
    };
    return { shortcuts, player, likedSongs, layout, press };
  }

  function element(html: string): HTMLElement {
    const host = document.createElement('div');
    host.innerHTML = html;
    document.body.append(host);
    return host.firstElementChild as HTMLElement;
  }

  afterEach(() => document.body.replaceChildren());

  it('plays and pauses with Space and stops the page from scrolling', () => {
    const { player, press } = setup();
    expect(press({ key: ' ' })).toEqual({ handled: true, prevented: true });
    expect(player.togglePlay).toHaveBeenCalledTimes(1);
  });

  it('leaves Space to buttons, links and fields', () => {
    const { player, press } = setup();
    for (const html of ['<button>x</button>', '<a href="/x">x</a>', '<input type="text">', '<textarea></textarea>', '<div contenteditable="true"></div>']) {
      expect(press({ key: ' ' }, element(html)).handled).toBe(false);
    }
    expect(player.togglePlay).not.toHaveBeenCalled();
  });

  it('skips with Ctrl/Cmd + arrows and seeks with Shift + arrows', () => {
    const { player, press } = setup();
    press({ key: 'ArrowRight', ctrlKey: true });
    press({ key: 'ArrowLeft', metaKey: true });
    press({ key: 'ArrowRight', shiftKey: true });
    press({ key: 'ArrowLeft', shiftKey: true });
    expect(player.next).toHaveBeenCalledTimes(1);
    expect(player.previous).toHaveBeenCalledTimes(1);
    expect(player.seekBy.mock.calls).toEqual([[5], [-5]]);
  });

  it('leaves the arrows to a slider and a field', () => {
    const { player, press } = setup();
    expect(press({ key: 'ArrowRight', shiftKey: true }, element('<div role="slider" tabindex="0"></div>')).handled).toBe(false);
    expect(press({ key: 'ArrowRight', ctrlKey: true }, element('<input type="search">')).handled).toBe(false);
    expect(player.seekBy).not.toHaveBeenCalled();
    expect(player.next).not.toHaveBeenCalled();
  });

  it('changes the volume with Ctrl + up/down and mutes with M', () => {
    const { player, press } = setup();
    press({ key: 'ArrowUp', ctrlKey: true });
    press({ key: 'ArrowDown', ctrlKey: true });
    press({ key: 'm' });
    expect(player.changeVolume.mock.calls).toEqual([[10], [-10]]);
    expect(player.toggleMute).toHaveBeenCalledTimes(1);
  });

  it('toggles shuffle and repeat with Ctrl + S/R (Windows) and Alt + S/R (Mac), instead of saving or reloading the page', () => {
    const { player, press } = setup();
    expect(press({ key: 's', ctrlKey: true }).prevented).toBe(true);
    expect(press({ key: 'r', ctrlKey: true }).prevented).toBe(true);
    // Option + S types "ß" on a Mac: the physical key decides.
    press({ key: 'ß', code: 'KeyS', altKey: true });
    press({ key: '®', code: 'KeyR', altKey: true });
    expect(player.toggleShuffle).toHaveBeenCalledTimes(2);
    expect(player.cycleRepeat).toHaveBeenCalledTimes(2);
  });

  it('likes the current song with Alt + Shift + B, and does nothing without one', () => {
    const ctx = setup();
    ctx.press({ key: 'B', code: 'KeyB', altKey: true, shiftKey: true });
    expect(ctx.likedSongs.toggle).toHaveBeenCalledWith({ id: 't1' });

    TestBed.resetTestingModule();
    const empty = setup({ track: null });
    empty.press({ key: 'B', code: 'KeyB', altKey: true, shiftKey: true });
    expect(empty.likedSongs.toggle).not.toHaveBeenCalled();
  });

  it('toggles the Now Playing view with Alt + Shift + R', () => {
    const { layout, press } = setup();
    press({ key: 'R', code: 'KeyR', altKey: true, shiftKey: true });
    expect(layout.toggleRightPanel).toHaveBeenCalledWith('now-playing');
  });

  it('focuses the search box with Ctrl + K and opens the list with Ctrl + /', () => {
    const { shortcuts, press } = setup();
    const input = element('<input id="global-search-input" type="search">') as HTMLInputElement;
    const showHelp = vi.fn();
    shortcuts.showHelp = showHelp;
    press({ key: 'k', ctrlKey: true });
    press({ key: '/', ctrlKey: true });
    expect(document.activeElement).toBe(input);
    expect(showHelp).toHaveBeenCalledTimes(1);
  });

  it('ignores keys inside a dialog, except the shortcuts list toggle', () => {
    const { shortcuts, player, press } = setup();
    const showHelp = vi.fn();
    shortcuts.showHelp = showHelp;
    const inside = element('<div role="dialog"><p tabindex="-1">x</p></div>').querySelector('p') as HTMLElement;
    expect(press({ key: ' ' }, inside).handled).toBe(false);
    expect(press({ key: 's', ctrlKey: true }, inside).handled).toBe(false);
    press({ key: '/', ctrlKey: true }, inside);
    expect(player.togglePlay).not.toHaveBeenCalled();
    expect(showHelp).toHaveBeenCalledTimes(1);
  });

  it('ignores plain letters and keys another handler already took', () => {
    const { player, press, shortcuts } = setup();
    expect(press({ key: 'a' }).handled).toBe(false);
    const taken = new KeyboardEvent('keydown', { key: ' ', cancelable: true });
    taken.preventDefault();
    shortcuts.handle(taken);
    expect(player.togglePlay).not.toHaveBeenCalled();
  });

  it("leaves typing alone when bound in a template like the app shell does (a handler returning false cancels the key)", () => {
    @Component({ template: '<input type="text" />', host: { '(document:keydown)': 'shortcuts.handle($event)' } })
    class Shell {
      protected readonly shortcuts = inject(PlayerShortcuts);
    }
    const { player } = setup();
    const fixture = TestBed.createComponent(Shell);
    fixture.detectChanges();
    const input = (fixture.nativeElement as HTMLElement).querySelector('input')!;
    document.body.append(fixture.nativeElement);

    const letter = new KeyboardEvent('keydown', { key: 'l', bubbles: true, cancelable: true });
    input.dispatchEvent(letter);
    expect(letter.defaultPrevented).toBe(false);

    const space = new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true });
    document.body.dispatchEvent(space);
    expect(space.defaultPrevented).toBe(true);
    expect(player.togglePlay).toHaveBeenCalledTimes(1);
  });
});
