import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { LikedSongs } from '@data/services/liked-songs.service';
import { PlayerService } from '@data/services/player.service';
import { ArtistNamesPipe } from '@shared/pipes/artist-names.pipe';

/** What the Miniplayer window shows: the cover, the song and the controls on hover. */
@Component({
  selector: 'app-miniplayer-view',
  imports: [FaIconComponent, ArtistNamesPipe],
  template: `
    @let track = player.track();
    @if (track) {
      <img class="miniplayer__cover" [src]="track.cover" alt="" />
    }
    <div class="miniplayer__overlay">
      <div class="miniplayer__info">
        <p class="miniplayer__title">{{ track ? track.title : 'Nothing playing' }}</p>
        @if (track) {
          <p class="miniplayer__artists">{{ track.artists | artistNames }}</p>
        }
      </div>
      <div class="miniplayer__controls">
        @if (track) {
          @let liked = likedSongs.isLiked(track.id);
          <button
            class="miniplayer__btn"
            type="button"
            [class.active]="liked"
            [title]="liked ? 'Remove from Liked Songs' : 'Add to Liked Songs'"
            [attr.aria-pressed]="liked"
            (click)="likedSongs.toggle(track)"
          >
            <fa-icon [icon]="['fas', liked ? 'circle-check' : 'circle-plus']" />
          </button>
        }
        <button class="miniplayer__btn" type="button" title="Previous" [disabled]="!track" (click)="player.previous()">
          <fa-icon [icon]="['fas', 'backward-step']" />
        </button>
        <button
          class="miniplayer__play-btn"
          type="button"
          [title]="player.isPlaying() ? 'Pause' : 'Play'"
          [disabled]="!track"
          (click)="player.togglePlay()"
        >
          <fa-icon [icon]="['fas', player.isPlaying() ? 'pause' : 'play']" />
        </button>
        <button class="miniplayer__btn" type="button" title="Next" [disabled]="!track" (click)="player.next()">
          <fa-icon [icon]="['fas', 'forward-step']" />
        </button>
      </div>
      <div class="miniplayer__progress" aria-hidden="true">
        <div class="miniplayer__progress-fill" [style.width.%]="player.progress()"></div>
      </div>
    </div>
  `,
  styles: `
    :host {
      background-color: var(--color-surface);
      color: var(--color-text);
      display: block;
      height: 100vh;
      overflow: hidden;
      position: relative;
      user-select: none;
      width: 100vw;
    }

    .miniplayer__cover {
      height: 100%;
      inset: 0;
      object-fit: cover;
      position: absolute;
      width: 100%;
    }

    .miniplayer__overlay {
      background: linear-gradient(to top, rgba(0, 0, 0, 0.85), rgba(0, 0, 0, 0.15) 60%, rgba(0, 0, 0, 0));
      display: flex;
      flex-direction: column;
      gap: 12px;
      height: 100%;
      justify-content: flex-end;
      opacity: 0;
      padding: 16px 16px 20px;
      position: relative;
      transition: opacity 0.15s ease-in-out;
    }

    :host(:hover) .miniplayer__overlay,
    :host(:focus-within) .miniplayer__overlay,
    .miniplayer__overlay:has(.miniplayer__title:only-child) {
      opacity: 1;
    }

    .miniplayer__info {
      display: flex;
      flex-direction: column;
      gap: 2px;
      min-width: 0;
    }

    .miniplayer__title {
      font-size: 1rem;
      font-weight: bold;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .miniplayer__artists {
      color: var(--color-text-muted);
      font-size: 0.8rem;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .miniplayer__controls {
      align-items: center;
      display: flex;
      gap: 16px;
      justify-content: center;
    }

    .miniplayer__btn {
      color: var(--color-text-muted);
      font-size: 1.25rem;
      padding: 4px;
    }

    .miniplayer__btn:hover:not(:disabled) {
      color: var(--color-text);
    }

    .miniplayer__btn.active {
      color: var(--color-accent);
    }

    .miniplayer__play-btn {
      align-items: center;
      background-color: var(--color-text);
      border-radius: 50%;
      color: black;
      display: inline-flex;
      font-size: 1.1rem;
      height: 40px;
      justify-content: center;
      width: 40px;
    }

    button:disabled {
      cursor: default;
      opacity: 0.4;
    }

    .miniplayer__progress {
      background-color: color-mix(in srgb, var(--color-text) 30%, transparent);
      border-radius: 2px;
      height: 3px;
    }

    .miniplayer__progress-fill {
      background-color: var(--color-text);
      border-radius: 2px;
      height: 100%;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MiniplayerView {
  protected readonly player = inject(PlayerService);
  protected readonly likedSongs = inject(LikedSongs);
}
