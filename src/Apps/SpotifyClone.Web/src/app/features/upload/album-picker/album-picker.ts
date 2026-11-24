import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { catchError, debounceTime, distinctUntilChanged, map, of, switchMap } from 'rxjs';
import { IngestionApi } from '@data/api/ingestion-api';
import { ImportAlbumOptionDto } from '@data/api/ingestion.dtos';
import { DraftSong, cleanName, referenceKey } from '@data/models/ingestion.models';
import { ImportDraft } from '@data/services/import-draft.service';
import { stateIcon, stateLabel } from '../draft-state';

interface AlbumOption {
  key: string;
  label: string;
  detail: string;
  disabled: boolean;
  isCreate: boolean;
  pick: () => void;
}

interface OptionGroup {
  heading: string;
  options: AlbumOption[];
}

const SEARCH_DEBOUNCE_MS = 250;
const PANEL_POSITIONS: ConnectedPosition[] = [
  { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 4 },
  { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -4 },
];

/**
 * The album of a song: one of this upload's albums, one on Stopify, or a new one.
 * Shows the current album until focused; typing then searches. With `stopifyOnly`, it only finds
 * albums on Stopify (the album card's "use an existing album instead").
 */
@Component({
  selector: 'app-album-picker',
  imports: [FaIconComponent, CdkConnectedOverlay, CdkOverlayOrigin],
  templateUrl: './album-picker.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'album-picker' },
})
export class AlbumPicker {
  private readonly draft = inject(ImportDraft);
  private readonly api = inject(IngestionApi);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Draft album id. */
  readonly value = input<string | null>(null);
  readonly label = input.required<string>();
  readonly placeholder = input('Choose an album');
  readonly stopifyOnly = input(false);
  /** A new album created here starts with this song's main artist and thumbnail. */
  readonly seedSong = input<DraftSong | undefined>(undefined);
  /** Required but empty, once Save was tried. */
  readonly invalid = input(false);
  readonly valueChange = output<string>();

  protected readonly positions = PANEL_POSITIONS;
  protected readonly stateIcon = stateIcon;
  protected readonly query = signal('');
  protected readonly isOpen = signal(false);
  protected readonly activeIndex = signal(-1);
  protected readonly panelWidth = signal(0);
  private readonly results = signal<ImportAlbumOptionDto[]>([]);

  protected readonly current = computed(() => this.draft.album(this.value()));

  protected readonly groups = computed<OptionGroup[]>(() => {
    const query = referenceKey(this.query());
    const currentId = this.value();

    const inUpload = this.stopifyOnly()
      ? []
      : this.draft
          .albums()
          .map(({ album }) => album)
          .filter((album) => album.id !== currentId && (!query || referenceKey(album.title).includes(query)))
          .map<AlbumOption>((album) => ({
            key: `draft:${album.id}`,
            label: album.title,
            detail: stateLabel(album.state),
            disabled: false,
            isCreate: false,
            pick: () => this.choose(album.id),
          }));

    const inUploadStopifyIds = new Set(
      this.draft
        .albums()
        .filter(({ album }) => album.id !== currentId || this.stopifyOnly())
        .map(({ album }) => album.option?.id),
    );
    const onStopify = query
      ? this.results()
          .filter((option) => this.stopifyOnly() || !inUploadStopifyIds.has(option.id))
          .map<AlbumOption>((option) => ({
            key: `stopify:${option.id}`,
            label: option.title,
            detail: albumDetail(option),
            disabled: !option.canUse,
            isCreate: false,
            pick: () => this.choose(this.draft.useExistingAlbum(option)),
          }))
      : [];

    const title = cleanName(this.query());
    const alreadyNew = this.draft.albums().some(({ album }) => album.state === 'new' && referenceKey(album.title) === query);
    const create: AlbumOption[] =
      title && !alreadyNew && !this.stopifyOnly()
        ? [
            {
              key: 'create',
              label: `Create album "${title}"`,
              detail: 'A new album on Stopify',
              disabled: false,
              isCreate: true,
              pick: () => this.choose(this.draft.createAlbum(title, this.seedSong())),
            },
          ]
        : [];

    return [
      { heading: 'In this upload', options: inUpload },
      { heading: 'On Stopify', options: onStopify },
      { heading: '', options: create },
    ].filter((group) => group.options.length > 0);
  });

  private readonly flatOptions = computed(() =>
    this.groups()
      .flatMap((group) => group.options)
      .filter((option) => !option.disabled),
  );

  constructor() {
    toObservable(this.query)
      .pipe(
        map((query) => cleanName(query)),
        debounceTime(SEARCH_DEBOUNCE_MS),
        distinctUntilChanged(),
        switchMap((query) =>
          query ? this.api.searchAlbums(query).pipe(catchError(() => of([]))) : of<ImportAlbumOptionDto[]>([]),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((results) => this.results.set(results));
  }

  protected open(): void {
    this.panelWidth.set(this.host.nativeElement.getBoundingClientRect().width);
    this.query.set('');
    this.isOpen.set(true);
    this.activeIndex.set(-1);
  }

  protected close(): void {
    this.isOpen.set(false);
    this.query.set('');
    this.activeIndex.set(-1);
  }

  protected onKeydown(event: KeyboardEvent, field: HTMLInputElement): void {
    const options = this.flatOptions();
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        event.preventDefault();
        if (options.length > 0) {
          const step = event.key === 'ArrowDown' ? 1 : -1;
          this.activeIndex.set((this.activeIndex() + step + options.length) % options.length);
        }
        return;
      }
      case 'Enter': {
        const option = options[this.activeIndex()] ?? (this.query().trim() ? options.at(-1) : undefined);
        if (option) {
          event.preventDefault();
          option.pick();
          field.blur();
        }
        return;
      }
      case 'Escape':
        event.preventDefault();
        field.blur();
        return;
      default:
        return;
    }
  }

  protected isActive(option: AlbumOption): boolean {
    return this.flatOptions()[this.activeIndex()] === option;
  }

  private choose(id: string): void {
    this.valueChange.emit(id);
    this.close();
  }
}

function albumDetail(album: ImportAlbumOptionDto): string {
  if (!album.canUse) {
    return "Not yours, so you can't add songs";
  }
  const status = album.status === 'published' ? 'Published' : 'Draft';
  return ['On Stopify', status, album.mainArtistNames.join(', ')].filter(Boolean).join(' · ');
}
