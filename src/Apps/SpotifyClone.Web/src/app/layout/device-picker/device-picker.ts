import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Directive,
  ElementRef,
  Injector,
  inject,
  signal,
} from '@angular/core';
import { ConnectedPosition, Overlay, OverlayRef } from '@angular/cdk/overlay';
import { ComponentPortal } from '@angular/cdk/portal';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';

const POSITIONS: ConnectedPosition[] = [
  { originX: 'center', originY: 'top', overlayX: 'center', overlayY: 'bottom', offsetY: -8 },
  { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -8 },
  { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -8 },
  { originX: 'center', originY: 'bottom', overlayX: 'center', overlayY: 'top', offsetY: 8 },
];

/**
 * Put on the "Connect to a device" button: a click opens the device list above it. The button
 * keeps the look of its toolbar (it's the host's own element).
 */
@Directive({
  selector: 'button[appDevicePicker]',
  host: {
    type: 'button',
    title: 'Connect to a device',
    'aria-haspopup': 'dialog',
    '[attr.aria-expanded]': 'open()',
    '[class.active]': 'open()',
    '(click)': 'toggle()',
  },
})
export class DevicePicker {
  private readonly overlay = inject(Overlay);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private overlayRef: OverlayRef | null = null;

  protected readonly open = signal(false);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.overlayRef?.dispose());
  }

  protected toggle(): void {
    if (this.open()) {
      this.close();
      return;
    }
    const ref = (this.overlayRef ??= this.createOverlay());
    ref.attach(new ComponentPortal(DevicePanel, null, this.injector));
    this.open.set(true);
  }

  private close(): void {
    this.overlayRef?.detach();
    this.open.set(false);
  }

  private createOverlay(): OverlayRef {
    const ref = this.overlay.create({
      positionStrategy: this.overlay
        .position()
        .flexibleConnectedTo(this.host)
        .withPositions(POSITIONS)
        .withPush(true)
        .withViewportMargin(8),
      scrollStrategy: this.overlay.scrollStrategies.reposition(),
    });
    ref.outsidePointerEvents().subscribe((event) => {
      // A click on the button itself toggles it.
      if (!this.host.nativeElement.contains(event.target as Node)) {
        this.close();
      }
    });
    ref.keydownEvents().subscribe((event) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        this.close();
        this.host.nativeElement.focus();
      }
    });
    ref.detachments().subscribe(() => this.open.set(false));
    return ref;
  }
}

/**
 * The device list. The API can't list a user's other devices yet, so it shows this browser and
 * how to play somewhere else.
 */
@Component({
  selector: 'app-device-panel',
  imports: [FaIconComponent],
  template: `
    <div class="device-picker" role="dialog" aria-labelledby="device-picker-title">
      <h2 id="device-picker-title" class="device-picker__title">Connect to a device</h2>
      <div class="device-picker__current">
        <span class="device-picker__current-icon" aria-hidden="true">
          <fa-icon [icon]="['fas', 'volume-high']" />
        </span>
        <div class="device-picker__current-text">
          <span class="device-picker__current-label">Current device</span>
          <span class="device-picker__current-name">This web browser</span>
          <span class="device-picker__current-detail">{{ deviceName }}</span>
        </div>
      </div>
      <p class="device-picker__section-title">No other devices found</p>
      <p class="device-picker__hint">
        Open Stopify on another device and sign in with the same account. Playback moves to the device you press play
        on.
      </p>
    </div>
  `,
  styleUrl: './device-picker.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DevicePanel {
  protected readonly deviceName = describeBrowser(typeof navigator === 'undefined' ? '' : navigator.userAgent);
}

/** "Chrome on Windows", from the user agent (the order matters: Edge and Opera also say Chrome). */
export function describeBrowser(userAgent: string): string {
  const browsers: [RegExp, string][] = [
    [/Edg\//, 'Edge'],
    [/OPR\/|Opera/, 'Opera'],
    [/Firefox\//, 'Firefox'],
    [/Chrome\/|CriOS/, 'Chrome'],
    [/Safari\//, 'Safari'],
  ];
  const systems: [RegExp, string][] = [
    [/Windows/, 'Windows'],
    [/Android/, 'Android'],
    [/iPhone|iPad|iPod/, 'iOS'],
    [/CrOS/, 'ChromeOS'],
    [/Mac OS X|Macintosh/, 'macOS'],
    [/Linux/, 'Linux'],
  ];
  const browser = browsers.find(([pattern]) => pattern.test(userAgent))?.[1] ?? 'Web browser';
  const system = systems.find(([pattern]) => pattern.test(userAgent))?.[1];
  return system ? `${browser} on ${system}` : browser;
}
