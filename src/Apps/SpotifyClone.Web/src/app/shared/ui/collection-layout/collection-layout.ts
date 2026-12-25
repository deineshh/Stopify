import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  computed,
  inject,
  input,
  output,
  TemplateRef,
} from '@angular/core';
import { CdkMenuTrigger } from '@angular/cdk/menu';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { AppearanceStore } from '@core/appearance/appearance.store';
import { LayoutStore } from '@core/layout/layout.store';
import { CoverLabel } from '../cover-label/cover-label';
import { DownloadButton } from '../downloads/download-button';
import { PlayButton } from '../play-button/play-button';
import { CoverLabel as CoverLabelModel } from '@data/models/catalog.models';
import { DownloadRef } from '@data/models/download.models';
import { PlaybackTarget } from '@data/models/player.models';
import { PlayerService } from '@data/services/player.service';

/** One entry of the "Owner • 2025 • 81 songs, 3 hr 30 min" line under the title. */
export interface CollectionMetaItem {
  text: string;
  /** Tooltip, e.g. the full release date behind a year. */
  title?: string;
  /** Renders the entry as a bold link (owner / artist). */
  link?: readonly string[];
}

/** Scroll distance (px) over which the compact sticky header fades in (mockup playlistPageHeaderBgChangeOnScroll.js). */
const HEADER_FADE_DISTANCE = 300;

/**
 * Frame shared by playlist, album, artist, genre, mix and profile pages: sticky mini header, hero
 * (cover, title, meta line) and the action bar. Page-specific content (track list, shelves, about) is projected
 * below the action bar. Buttons are rendered here — set `following` / `saved` to `null` to hide them.
 * The page changes them (`follow`, `save`), so a button only shows what really happened.
 */
@Component({
  selector: 'app-collection-layout',
  imports: [RouterLink, FaIconComponent, CoverLabel, DownloadButton, PlayButton, CdkMenuTrigger],
  templateUrl: './collection-layout.html',
  styleUrl: './collection-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CollectionLayout {
  private readonly layout = inject(LayoutStore);
  private readonly appearance = inject(AppearanceStore);
  /** The Shuffle button is the player's shuffle (applied to the next play when nothing plays yet). */
  protected readonly player = inject(PlayerService);

  readonly title = input.required<string>();
  /** An empty one leaves only the title (genres without a picture). */
  readonly cover = input.required<string>();
  readonly coverShape = input<'square' | 'circle'>('square');
  /** The name on the cover (mixes). */
  readonly coverLabel = input<CoverLabelModel | null>(null);
  /** Small label above the title ("Public Playlist", "Album", "Verified Artist"). */
  readonly eyebrow = input<string>();
  readonly verified = input(false, { transform: booleanAttribute });
  readonly description = input<string | null>();
  readonly meta = input<readonly CollectionMetaItem[]>([]);
  /** Extra lines under the meta line, e.g. "18 Public Playlists" on profiles. */
  readonly details = input<readonly string[]>([]);
  /** Shows "Choose photo" on hover (the owner's own playlists). */
  readonly editableCover = input(false, { transform: booleanAttribute });

  /** Shows the big play buttons and Shuffle (not on profiles: there's nothing to play). */
  readonly playable = input(true, { transform: booleanAttribute });
  /** What the big play buttons start (and show as playing). */
  readonly target = input<PlaybackTarget | null>(null);
  /** `null` hides the Follow button. */
  readonly following = input<boolean | null>(null);
  /** The Follow button was clicked, to follow or to stop. */
  readonly follow = output<void>();
  /** `null` hides the Save button. */
  readonly saved = input<boolean | null>(null);
  /** The Save button was clicked, to save or to remove. */
  readonly save = output<void>();
  /** Albums and playlists can be downloaded. */
  protected readonly download = computed<DownloadRef | null>(() => {
    const target = this.target();
    return target?.kind === 'album' || target?.kind === 'playlist' ? { kind: target.kind, id: target.id } : null;
  });
  /** Shows "Invite collaborators" (your own playlists); `invite` fires on click. */
  readonly showInvite = input(false, { transform: booleanAttribute });
  readonly invite = output<void>();
  readonly showViewAs = input(true, { transform: booleanAttribute });
  /** Menu for the "…" button (a cdkMenu template; `null` hides the button) and the data it receives as `$implicit`. */
  readonly moreMenu = input<TemplateRef<unknown> | null>(null);
  readonly moreMenuData = input<unknown>(null);
  /** The owner can click the title or the cover to edit the details (Spotify's "Edit details"). */
  readonly editable = input(false, { transform: booleanAttribute });
  readonly edit = output<void>();

  protected readonly headerOpacity = computed(() =>
    Math.min(this.layout.mainScrollTop() / HEADER_FADE_DISTANCE, 1),
  );

  protected readonly followLabel = computed(() => {
    const labels = this.appearance.skin().followLabels ?? { follow: 'Follow', following: 'Following' };
    return this.following() ? labels.following : labels.follow;
  });
}
