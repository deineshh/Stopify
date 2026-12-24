import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { tileColor } from '@data/api/catalog.mappers';
import { PlayerService } from '@data/services/player.service';
import { LyricsView } from '@shared/ui/lyrics-view/lyrics-view';

/** The current song's lyrics in the main view, on a color of the song's own (the microphone in the player bar). */
@Component({
  selector: 'app-lyrics-page',
  imports: [LyricsView],
  template: `
    <h1 class="visually-hidden">Lyrics</h1>
    <app-lyrics-view class="lyrics-page__lyrics" />
  `,
  styleUrl: './lyrics-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[style.--lyrics-page-color]': 'color()' },
})
export class LyricsPage {
  private readonly player = inject(PlayerService);

  protected readonly color = computed(() => {
    const track = this.player.track();
    return track ? tileColor(track.id) : null;
  });
}
