import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { LayoutStore } from '@core/layout/layout.store';
import { QueueList } from '../queue-list/queue-list';

/** Right sidebar "Queue" view: the current song and what plays after it. */
@Component({
  selector: 'app-queue-panel',
  imports: [FaIconComponent, QueueList],
  templateUrl: './queue-panel.html',
  styleUrl: './queue-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'queue-view__main-group' },
})
export class QueuePanel {
  protected readonly layout = inject(LayoutStore);
  private readonly appearance = inject(AppearanceStore);

  protected readonly title = computed(() => this.appearance.skin().queueTitle ?? 'Queue');
}
