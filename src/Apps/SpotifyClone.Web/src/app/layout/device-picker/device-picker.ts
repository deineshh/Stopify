import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Directive,
  ElementRef,
  Injector,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ConnectedPosition, Overlay, OverlayRef } from '@angular/cdk/overlay';
import { ComponentPortal } from '@angular/cdk/portal';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { IconName } from '@fortawesome/fontawesome-svg-core';
import { AuthStore } from '@core/auth/auth.store';
import { apiResource } from '@core/connection/api-resource';
import { DEVICE_ID } from '@core/playback/device-id';
import { DEVICE_INFO } from '@core/playback/device-info';
import { PlaybackSignals } from '@core/playback/playback-signals';
import { PlaybackApi } from '@data/api/playback-api';
import { DeviceDto } from '@data/api/playback.dtos';
import { PlayerService } from '@data/services/player.service';

const POSITIONS: ConnectedPosition[] = [
  { originX: 'center', originY: 'top', overlayX: 'center', overlayY: 'bottom', offsetY: -8 },
  { originX: 'end', originY: 'top', overlayX: 'end', overlayY: 'bottom', offsetY: -8 },
  { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -8 },
  { originX: 'center', originY: 'bottom', overlayX: 'center', overlayY: 'top', offsetY: 8 },
];

/**
 * Put on the "Connect to a device" button: a click opens the device list above it. The button
 * keeps the look of its toolbar (it's the host's own element), and stays active while the player
 * controls another device.
 */
@Directive({
  selector: 'button[appDevicePicker]',
  host: {
    type: 'button',
    '[title]': 'title()',
    'aria-haspopup': 'dialog',
    '[attr.aria-expanded]': 'open()',
    '[class.active]': 'open() || player.remoteDevice()',
    '(click)': 'toggle()',
  },
})
export class DevicePicker {
  private readonly overlay = inject(Overlay);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly player = inject(PlayerService);
  private overlayRef: OverlayRef | null = null;

  protected readonly open = signal(false);
  protected readonly title = computed(() => {
    const device = this.player.remoteDevice();
    return device ? `Playing on ${device.name}` : 'Connect to a device';
  });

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

/** Stands for the type in the list. */
const DEVICE_ICONS: Record<DeviceDto['type'], IconName> = {
  computer: 'laptop',
  smartphone: 'mobile-screen',
  tablet: 'tablet-screen-button',
};

/** The user's devices that are online: where it plays now, and the others it can move to. */
@Component({
  selector: 'app-device-panel',
  imports: [FaIconComponent],
  templateUrl: './device-panel.html',
  styleUrl: './device-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DevicePanel {
  private readonly api = inject(PlaybackApi);
  private readonly auth = inject(AuthStore);
  private readonly player = inject(PlayerService);
  private readonly deviceId = inject(DEVICE_ID);
  private readonly info = inject(DEVICE_INFO);

  private readonly devices = apiResource({
    params: () => this.auth.user()?.id,
    stream: () => this.api.devices(),
  });
  private readonly list = computed(() => (this.devices.hasValue() ? this.devices.value() : []));

  /** Where the session is; this browser if it's nowhere (or its device is offline). */
  private readonly active = computed(() => this.list().find((device) => device.isActive));
  protected readonly current = computed<DeviceItem>(() =>
    this.toItem(this.active() ?? { ...this.info, id: this.deviceId, isActive: false, volume: null }),
  );
  protected readonly others = computed(() =>
    this.list()
      .filter((device) => device.id !== this.current().device.id)
      .map((device) => this.toItem(device)),
  );

  constructor() {
    inject(PlaybackSignals)
      .devicesChanged.pipe(takeUntilDestroyed())
      .subscribe(() => this.devices.reload());
  }

  protected select(device: DeviceDto): void {
    this.player.moveTo(device);
  }

  private toItem(device: DeviceDto): DeviceItem {
    const here = device.id === this.deviceId;
    return {
      device,
      icon: DEVICE_ICONS[device.type],
      name: here ? 'This web browser' : device.name,
      detail: here ? device.name : null,
    };
  }
}

interface DeviceItem {
  device: DeviceDto;
  icon: IconName;
  name: string;
  detail: string | null;
}
