import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DevicePicker, describeBrowser } from './device-picker';
import { provideTestDefaults } from '../../testing/test-providers';

@Component({
  imports: [DevicePicker],
  template: `<button appDevicePicker class="toolbar-btn">Devices</button><p class="outside">x</p>`,
})
class Host {}

describe('DevicePicker', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: provideTestDefaults() });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    const panel = () => document.querySelector('.device-picker');
    return { fixture, button, panel };
  }

  it('opens the device list above its button and closes it again', () => {
    const { fixture, button, panel } = setup();
    expect(button.getAttribute('title')).toBe('Connect to a device');
    expect(button.getAttribute('type')).toBe('button');
    expect(button.classList).toContain('toolbar-btn');

    button.click();
    fixture.detectChanges();
    expect(button.getAttribute('aria-expanded')).toBe('true');
    expect(button.classList).toContain('active');
    expect(panel()?.textContent).toContain('This web browser');
    expect(panel()?.textContent).toContain('No other devices found');

    button.click();
    fixture.detectChanges();
    expect(button.getAttribute('aria-expanded')).toBe('false');
    expect(panel()).toBeNull();
  });

  it('closes on Escape and gives focus back to the button', () => {
    const { fixture, button, panel } = setup();
    button.click();
    fixture.detectChanges();
    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();
    expect(panel()).toBeNull();
    expect(document.activeElement).toBe(button);
  });

  it('names this browser from its user agent', () => {
    const windowsChrome =
      'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36';
    const edge = windowsChrome + ' Edg/131.0';
    const iphoneSafari =
      'Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1';
    const macFirefox = 'Mozilla/5.0 (Macintosh; Intel Mac OS X 14.0; rv:132.0) Gecko/20100101 Firefox/132.0';
    expect(describeBrowser(windowsChrome)).toBe('Chrome on Windows');
    expect(describeBrowser(edge)).toBe('Edge on Windows');
    expect(describeBrowser(iphoneSafari)).toBe('Safari on iOS');
    expect(describeBrowser(macFirefox)).toBe('Firefox on macOS');
    expect(describeBrowser('')).toBe('Web browser');
  });
});
