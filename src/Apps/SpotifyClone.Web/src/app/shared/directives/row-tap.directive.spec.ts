import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RowTapDirective } from './row-tap.directive';

@Component({
  imports: [RowTapDirective],
  template: `<div class="row" (appRowTap)="taps = taps + 1">
    <span class="title">Song</span>
    <a class="link" href="#album" (click)="opened = opened + 1">Album</a>
    <button class="more" (click)="menus = menus + 1"><i>…</i></button>
  </div>`,
})
class Host {
  taps = 0;
  opened = 0;
  menus = 0;
}

describe('RowTapDirective', () => {
  function setup(touch: boolean) {
    vi.stubGlobal('matchMedia', (query: string) => ({ matches: touch && query === '(hover: none)' }));
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    return { host: fixture.componentInstance, click: (selector: string) => el.querySelector<HTMLElement>(selector)!.click() };
  }

  afterEach(() => vi.unstubAllGlobals());

  it('takes a tap on the row and its links, not on its buttons', () => {
    const { host, click } = setup(true);
    click('.title');
    click('.link');
    expect([host.taps, host.opened]).toEqual([2, 0]);
    click('.more i');
    expect([host.taps, host.menus]).toEqual([2, 1]);
  });

  it('leaves a mouse alone', () => {
    const { host, click } = setup(false);
    click('.title');
    click('.link');
    expect([host.taps, host.opened]).toEqual([0, 1]);
  });
});
