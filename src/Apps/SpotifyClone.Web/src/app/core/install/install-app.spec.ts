import { TestBed } from '@angular/core/testing';
import { ToastService } from '../notifications/toast.service';
import { InstallApp } from './install-app';

describe('InstallApp', () => {
  function setup(navigator: object = {}) {
    for (const [name, value] of Object.entries(navigator)) {
      Object.defineProperty(window.navigator, name, { value, configurable: true });
    }
    const app = TestBed.inject(InstallApp);
    app.watch();
    return app;
  }

  afterEach(() => {
    Reflect.deleteProperty(window.navigator, 'standalone');
    Reflect.deleteProperty(window.navigator, 'maxTouchPoints');
  });

  it('installs once the browser is ready to', () => {
    const app = setup();
    expect(app.available()).toBe(false);

    const event = Object.assign(new Event('beforeinstallprompt', { cancelable: true }), {
      prompt: vi.fn().mockResolvedValue(undefined),
    });
    window.dispatchEvent(event);
    expect(event.defaultPrevented).toBe(true);
    expect(app.available()).toBe(true);

    app.install();
    expect(event.prompt).toHaveBeenCalledTimes(1);
    expect(app.available()).toBe(false);
  });

  it('explains how on an iPhone, where only the user can do it', () => {
    const app = setup({ standalone: false, maxTouchPoints: 5 });
    expect(app.available()).toBe(true);
    app.install();
    expect(TestBed.inject(ToastService).current()?.text).toContain('Add to Home Screen');
  });

  it("isn't offered in the installed app", () => {
    expect(setup({ standalone: true, maxTouchPoints: 5 }).available()).toBe(false);
  });
});
