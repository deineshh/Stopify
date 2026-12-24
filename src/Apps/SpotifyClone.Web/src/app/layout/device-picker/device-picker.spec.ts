import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { DEVICE_ID } from '@core/playback/device-id';
import { DEVICE_INFO } from '@core/playback/device-info';
import { PlayerService } from '@data/services/player.service';
import { DevicePicker } from './device-picker';
import { mockAuthStore } from '../../testing/auth-store.mock';
import { fakeHub } from '../../testing/hub.fake';
import { provideTestDefaults } from '../../testing/test-providers';

@Component({
  imports: [DevicePicker],
  template: `<button appDevicePicker class="toolbar-btn">Devices</button><p class="outside">x</p>`,
})
class Host {}

const device = (id: string, name: string, type: string, isActive = false) => ({ id, name, type, isActive });
const HERE = device('here', 'Chrome on Windows', 'computer');
const PHONE = device('phone', 'Safari on iOS', 'smartphone');

describe('DevicePicker', () => {
  function setup(status: 'anonymous' | 'authenticated' = 'anonymous') {
    const hub = fakeHub();
    TestBed.configureTestingModule({
      providers: [
        ...provideTestDefaults(),
        mockAuthStore(status).provider,
        hub.provider,
        { provide: DEVICE_ID, useValue: 'here' },
        { provide: DEVICE_INFO, useValue: { name: 'Chrome on Windows', type: 'computer' } },
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    const panel = () => document.querySelector('.device-picker');
    const answer = async (devices: object[]) => {
      http.expectOne('/api/v1/me/playback/devices').flush(devices);
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const open = async (devices: object[]) => {
      button.click();
      fixture.detectChanges();
      await answer(devices);
    };
    const current = () => panel()?.querySelector('.device-picker__current')?.textContent;
    const others = () => [...panel()!.querySelectorAll('.device-picker__device')].map((item) => item.textContent?.trim());
    return { fixture, http, hub, button, panel, open, answer, current, others };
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
    expect(panel()?.textContent).toContain('Chrome on Windows');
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

  it('lists the other devices and moves playback to the one picked', async () => {
    const { open, current, others, panel } = setup('authenticated');
    const moveTo = vi.spyOn(TestBed.inject(PlayerService), 'moveTo').mockImplementation(() => undefined);
    await open([HERE, PHONE]);
    expect(current()).toContain('This web browser');
    expect(others()).toEqual(['Safari on iOS']);

    panel()!.querySelector<HTMLButtonElement>('.device-picker__device')!.click();
    expect(moveTo).toHaveBeenCalledWith(PHONE);
  });

  it('shows where it plays now, and follows when that changes', async () => {
    const { fixture, hub, open, answer, current, others } = setup('authenticated');
    await open([HERE, { ...PHONE, isActive: true }]);
    expect(current()).toContain('Safari on iOS');
    expect(others()[0]).toContain('This web browser');

    hub.latest()!.emit('ReceiveDevicesChanged');
    fixture.detectChanges();
    await answer([{ ...HERE, isActive: true }]);
    expect(current()).toContain('This web browser');
    expect(others()).toEqual([]);
  });
});
