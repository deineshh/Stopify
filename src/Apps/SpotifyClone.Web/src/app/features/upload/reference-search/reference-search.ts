import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Observable, catchError, debounceTime, distinctUntilChanged, map, of, switchMap } from 'rxjs';
import { IngestionApi } from '@data/api/ingestion-api';
import { ImportAlbumOptionDto, ImportArtistOptionDto } from '@data/api/ingestion.dtos';

/** One search result, whichever kind was searched. */
export interface ReferenceOption {
  id: string;
  label: string;
  detail: string;
  disabled: boolean;
  artist?: ImportArtistOptionDto;
  album?: ImportAlbumOptionDto;
}

const MIN_QUERY_LENGTH = 2;
const DEBOUNCE_MS = 250;

/**
 * "Search Stopify" for one artist or album of the import form, when the automatic match picked
 * the wrong one or none. Results the user can't use are shown greyed out with the reason.
 */
@Component({
  selector: 'app-reference-search',
  template: `
    <input
      class="reference-search__input"
      type="search"
      autocomplete="off"
      [attr.aria-label]="label()"
      [placeholder]="kind() === 'artist' ? 'Search artists' : 'Search albums'"
      [value]="query()"
      (input)="query.set($any($event.target).value)"
    />
    @if (results().length > 0) {
      <ul class="reference-search__results" [attr.aria-label]="label() + ' results'">
        @for (option of results(); track option.id) {
          <li>
            <button
              class="reference-search__result"
              type="button"
              [disabled]="option.disabled"
              (click)="pick(option)"
            >
              <span class="reference-search__result-label">{{ option.label }}</span>
              <span class="reference-search__result-detail">{{ option.detail }}</span>
            </button>
          </li>
        }
      </ul>
    } @else if (searched() && query().trim().length >= minLength) {
      <p class="reference-search__empty">Nothing found.</p>
    }
  `,
  styleUrl: './reference-search.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'reference-search' },
})
export class ReferenceSearch {
  private readonly api = inject(IngestionApi);

  readonly kind = input.required<'artist' | 'album'>();
  readonly label = input('Search Stopify');
  readonly picked = output<ReferenceOption>();

  protected readonly minLength = MIN_QUERY_LENGTH;
  protected readonly query = signal('');
  protected readonly results = signal<ReferenceOption[]>([]);
  protected readonly searched = signal(false);

  constructor() {
    toObservable(this.query)
      .pipe(
        map((query) => query.trim()),
        debounceTime(DEBOUNCE_MS),
        distinctUntilChanged(),
        switchMap((query) => (query.length < MIN_QUERY_LENGTH ? of(null) : this.search(query))),
        takeUntilDestroyed(),
      )
      .subscribe((results) => {
        this.searched.set(results !== null);
        this.results.set(results ?? []);
      });
  }

  protected pick(option: ReferenceOption): void {
    this.picked.emit(option);
    this.query.set('');
    this.results.set([]);
    this.searched.set(false);
  }

  private search(query: string): Observable<ReferenceOption[]> {
    const options: Observable<ReferenceOption[]> =
      this.kind() === 'artist'
        ? this.api.searchArtists(query).pipe(map((artists) => artists.map(artistOption)))
        : this.api.searchAlbums(query).pipe(map((albums) => albums.map(albumOption)));
    return options.pipe(catchError(() => of([])));
  }
}

export function artistOption(artist: ImportArtistOptionDto): ReferenceOption {
  return {
    id: artist.id,
    label: artist.name,
    detail: artist.canUseAsMainArtist ? 'Artist' : 'Artist · featured only',
    disabled: false,
    artist,
  };
}

export function albumOption(album: ImportAlbumOptionDto): ReferenceOption {
  const by = album.mainArtistNames.join(', ');
  const status = album.status === 'published' ? 'Published' : 'Draft';
  return {
    id: album.id,
    label: album.title,
    detail: album.canUse ? [status, by].filter(Boolean).join(' · ') : "Not yours — can't add songs",
    disabled: !album.canUse,
    album,
  };
}
