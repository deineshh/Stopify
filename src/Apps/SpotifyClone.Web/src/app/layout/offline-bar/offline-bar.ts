import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Connection } from '@core/connection/connection';
import { DownloadStore } from '@data/services/downloads/download-store';

/** Says that there's no connection, across the top of every layout. */
@Component({
  selector: 'app-offline-bar',
  template: `
    @if (!connection.online()) {
      <p class="offline-bar__text">
        You're offline.{{ downloads.isValid() && downloads.songCount() ? ' Your downloads still play.' : '' }}
      </p>
    }
  `,
  styles: `
    :host {
      display: block;
      flex-shrink: 0;
    }

    .offline-bar__text {
      background-color: var(--color-elevated);
      color: var(--color-text);
      font-size: 0.8125rem;
      font-weight: 500;
      padding: 6px 16px;
      text-align: center;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { role: 'status' },
})
export class OfflineBar {
  protected readonly connection = inject(Connection);
  protected readonly downloads = inject(DownloadStore);
}
