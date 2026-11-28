import { TestBed } from '@angular/core/testing';
import { ApplicationRef } from '@angular/core';
import { Miniplayer } from './miniplayer';
import { playbackTestBed } from '../../testing/playback.harness';

describe('Miniplayer', () => {
  function fakePipWindow() {
    const doc = document.implementation.createHTMLDocument('pip');
    const listeners = new Map<string, () => void>();
    return {
      document: doc,
      addEventListener: (type: string, listener: () => void) => listeners.set(type, listener),
      close: vi.fn(() => listeners.get('pagehide')?.()),
    };
  }

  afterEach(() => {
    delete (window as { documentPictureInPicture?: unknown }).documentPictureInPicture;
  });

  it("isn't offered where the browser has no Document Picture-in-Picture", () => {
    playbackTestBed();
    expect(TestBed.inject(Miniplayer).supported).toBe(false);
  });

  it('moves a live player view into its window, with the page styles, and cleans up when it closes', async () => {
    const pip = fakePipWindow();
    const requestWindow = vi.fn(async () => pip);
    (window as { documentPictureInPicture?: unknown }).documentPictureInPicture = { requestWindow, window: null };
    const style = document.createElement('style');
    style.textContent = '.page-style {}';
    document.head.append(style);

    const bed = playbackTestBed();
    const miniplayer = TestBed.inject(Miniplayer);
    expect(miniplayer.supported).toBe(true);

    await bed.startPlaying({ kind: 'album', id: 'a1' }, 't1');
    await miniplayer.open();
    expect(requestWindow).toHaveBeenCalledWith({ width: 320, height: 320 });
    expect(miniplayer.isOpen()).toBe(true);
    TestBed.inject(ApplicationRef).tick();

    const view = pip.document.querySelector('app-miniplayer-view')!;
    expect(view.querySelector('.miniplayer__title')?.textContent).toContain('Song t1');
    expect([...pip.document.head.querySelectorAll('style')].some((s) => s.textContent === '.page-style {}')).toBe(true);
    expect(pip.document.querySelector('base')).not.toBeNull();

    // The controls work from that window.
    view.querySelector<HTMLButtonElement>('.miniplayer__play-btn')!.click();
    expect(bed.engine.pause).toHaveBeenCalled();

    miniplayer.toggle();
    expect(pip.close).toHaveBeenCalled();
    expect(miniplayer.isOpen()).toBe(false);
    expect(pip.document.querySelector('app-miniplayer-view')?.childElementCount ?? 0).toBe(0);
    style.remove();
  });

  it('passes the shortcuts pressed in its window to the player', async () => {
    const pip = fakePipWindow();
    (window as { documentPictureInPicture?: unknown }).documentPictureInPicture = { requestWindow: async () => pip, window: null };
    const bed = playbackTestBed();
    await bed.startPlaying({ kind: 'album', id: 'a1' }, 't1');
    await TestBed.inject(Miniplayer).open();

    pip.document.body.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true }));
    expect(bed.engine.pause).toHaveBeenCalled();
  });
});
