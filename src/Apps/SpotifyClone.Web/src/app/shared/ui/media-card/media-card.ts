import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MediaCard as MediaCardModel } from '@data/models/catalog.models';
import { CollectionRef } from '@data/models/collection.models';
import { PlaybackTarget } from '@data/models/player.models';
import { CoverLabel } from '../cover-label/cover-label';
import { PlayButton } from '../play-button/play-button';

/** Album / playlist / artist tile used inside shelves (mockup `.track-item`). */
@Component({
  selector: 'app-media-card',
  imports: [NgTemplateOutlet, RouterLink, CoverLabel, PlayButton],
  templateUrl: './media-card.html',
  styleUrl: './media-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'track-item play-btn-parent',
    role: 'listitem',
    // Profiles have no page yet, so nothing to open.
    '[class.track-item--static]': '!link()',
  },
})
export class MediaCard {
  readonly item = input.required<MediaCardModel>();

  /** Albums, singles and EPs open the album page, the others the page of their kind. */
  protected readonly link = computed(() => cardLink(this.item()));
  protected readonly target = computed(() => cardTarget(this.item()));
  /** What its menu is about (see `MediaShelf`); profiles have none. */
  readonly collection = computed(() => cardCollection(this.item()));
}

function cardCollection(card: MediaCardModel): CollectionRef | null {
  const { id, title, coverLabel, authors: artists } = card;
  const name = title ?? coverLabel?.text ?? '';
  switch (card.kind) {
    case 'album':
    case 'single':
    case 'ep':
      return { kind: 'album', id, name, artists };
    case 'artist':
    case 'playlist':
    case 'mix':
      return { kind: card.kind, id, name };
    case 'profile':
      return null;
  }
}

/** What the card's play button starts; profiles have nothing to play. */
export function cardTarget(card: MediaCardModel): PlaybackTarget | null {
  switch (card.kind) {
    case 'album':
    case 'single':
    case 'ep':
      return { kind: 'album', id: card.id };
    case 'artist':
      return { kind: 'artist', id: card.id };
    case 'playlist':
      return { kind: 'playlist', id: card.id };
    case 'mix':
      return { kind: 'mix', id: card.id };
    case 'profile':
      return null;
  }
}

export function cardLink(card: MediaCardModel): string[] | null {
  switch (card.kind) {
    case 'album':
    case 'single':
    case 'ep':
      return ['/album', card.id];
    case 'artist':
      return ['/artist', card.id];
    case 'playlist':
      return ['/playlist', card.id];
    case 'mix':
      return ['/mix', card.id];
    case 'profile':
      return null; // no profile page yet
  }
}
