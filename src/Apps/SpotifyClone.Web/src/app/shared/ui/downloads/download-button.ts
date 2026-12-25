import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { DownloadRef } from '@data/models/download.models';
import { DownloadActions } from './download-actions';

/**
 * Downloads an album or a playlist to this device, shows how far it is, and removes it again.
 * Applied to a native `<button>` like the play button:
 *
 *   <button [appDownloadButton]="{ kind: 'album', id }" name="Gorilla"></button>
 */
@Component({
  selector: 'button[appDownloadButton]',
  imports: [FaIconComponent],
  template: `
    <span class="download-button__icon" [style.--download-progress]="status()?.progress">
      <fa-icon [icon]="['fas', 'arrow-down']" />
    </span>
    @if (status()?.state === 'downloading') {
      <span class="visually-hidden" role="status">Downloading {{ name() }}, {{ percent() }}%</span>
    }
  `,
  styleUrl: './download-button.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    type: 'button',
    class: 'download-button',
    '[class.waiting]': "status() && status()?.state !== 'done'",
    '[class.done]': "status()?.state === 'done'",
    '[title]': 'title()',
    '[attr.aria-pressed]': '!!status()',
    '(click)': 'actions.toggle(appDownloadButton(), name())',
  },
})
export class DownloadButton {
  protected readonly actions = inject(DownloadActions);

  readonly appDownloadButton = input.required<DownloadRef>();
  /** What the album or the playlist is called. */
  readonly name = input.required<string>();

  protected readonly status = computed(() => this.actions.status(this.appDownloadButton()));
  /** In steps, so a screen reader doesn't read every single percent. */
  protected readonly percent = computed(() => Math.floor((this.status()?.progress ?? 0) * 10) * 10);
  protected readonly title = computed(() => {
    const status = this.status();
    if (!status) {
      return `Download ${this.name()}`;
    }
    return status.state === 'waiting' ? 'Waiting to download' : `Remove ${this.name()} from downloads`;
  });
}
