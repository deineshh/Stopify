import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { catchError, debounceTime, distinctUntilChanged, map, of, switchMap } from 'rxjs';
import { IngestionApi } from '@data/api/ingestion-api';
import { ImportArtistOptionDto } from '@data/api/ingestion.dtos';
import { DraftArtist, cleanName, referenceKey } from '@data/models/ingestion.models';
import { ImportDraft } from '@data/services/import-draft.service';
import { stateIcon, stateLabel } from '../draft-state';

/** One row of the dropdown. */
interface ArtistOption {
  key: string;
  label: string;
  detail: string;
  disabled: boolean;
  pick: () => void;
}

interface OptionGroup {
  heading: string;
  options: ArtistOption[];
}

const SEARCH_DEBOUNCE_MS = 250;
const PANEL_POSITIONS: ConnectedPosition[] = [
  { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 4 },
  { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -4 },
];

/**
 * Artists of a song or an album as chips: ✓ on Stopify, + new, or ! unsure (click it to choose).
 * Typing searches the artists already in this upload and Stopify's, and offers to create one.
 * Picking an artist anywhere makes it the same draft artist everywhere (see `ImportDraft`).
 */
@Component({
  selector: 'app-artist-picker',
  imports: [FaIconComponent, CdkConnectedOverlay, CdkOverlayOrigin],
  templateUrl: './artist-picker.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'artist-picker' },
})
export class ArtistPicker {
  private readonly draft = inject(ImportDraft);
  private readonly api = inject(IngestionApi);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Draft artist ids. */
  readonly value = input.required<readonly string[]>();
  readonly label = input.required<string>();
  readonly placeholder = input('Add an artist');
  /** Main artists must be the user's own; featured ones may be anyone's. */
  readonly role = input<'main' | 'featured'>('main');
  /** Required but empty, once Save was tried. */
  readonly invalid = input(false);
  readonly valueChange = output<string[]>();

  private readonly inputRef = viewChild.required<ElementRef<HTMLInputElement>>('field');

  protected readonly positions = PANEL_POSITIONS;
  protected readonly stateIcon = stateIcon;
  protected readonly stateLabel = stateLabel;
  protected readonly query = signal('');
  protected readonly isOpen = signal(false);
  /** The unsure chip being settled, when the panel asks "who is this?". */
  protected readonly resolving = signal<string | null>(null);
  protected readonly activeIndex = signal(-1);
  protected readonly panelWidth = signal(0);
  private readonly results = signal<ImportArtistOptionDto[]>([]);

  protected readonly selected = computed(() =>
    this.value()
      .map((id) => this.draft.artist(id))
      .filter((artist): artist is DraftArtist => !!artist),
  );

  protected readonly groups = computed<OptionGroup[]>(() => {
    const resolvingId = this.resolving();
    const resolving = resolvingId ? this.draft.artist(resolvingId) : undefined;
    return resolving ? this.resolveGroups(resolving) : this.searchGroups();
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
          query ? this.api.searchArtists(query).pipe(catchError(() => of([]))) : of<ImportArtistOptionDto[]>([]),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((results) => this.results.set(results));
  }

  protected isNotOwn(artist: DraftArtist): boolean {
    return this.role() === 'main' && artist.state === 'existing' && artist.option?.canUseAsMainArtist === false;
  }

  protected chipTitle(artist: DraftArtist): string {
    if (this.isNotOwn(artist)) {
      return `${artist.name} isn't your artist, so it can only be featured`;
    }
    return artist.state === 'unsure' ? `Choose who "${artist.name}" is` : stateLabel(artist.state);
  }

  protected open(): void {
    this.panelWidth.set(this.host.nativeElement.getBoundingClientRect().width);
    this.isOpen.set(true);
    this.activeIndex.set(-1);
  }

  /** Typed text that wasn't picked is dropped, so it never looks like a value. */
  protected close(): void {
    this.isOpen.set(false);
    this.query.set('');
    this.resolving.set(null);
    this.activeIndex.set(-1);
  }

  protected onInput(value: string): void {
    this.query.set(value);
    this.resolving.set(null);
    if (!this.isOpen()) {
      this.open();
    }
  }

  /** Clicking an unsure chip asks who it is; other chips just keep the field focused. */
  protected chipClicked(artist: DraftArtist): void {
    this.inputRef().nativeElement.focus();
    if (artist.state === 'unsure') {
      this.open();
      this.resolving.set(artist.id);
    }
  }

  protected remove(id: string): void {
    this.valueChange.emit(this.value().filter((value) => value !== id));
  }

  protected onKeydown(event: KeyboardEvent): void {
    const options = this.flatOptions();
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        event.preventDefault();
        if (!this.isOpen()) {
          this.open();
          return;
        }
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
        }
        return;
      }
      case 'Escape':
        if (this.isOpen()) {
          event.preventDefault();
          this.close();
        }
        return;
      case 'Backspace':
        if (!this.query() && this.value().length > 0) {
          this.remove(this.value()[this.value().length - 1]);
        }
        return;
      default:
        return;
    }
  }

  protected isActive(option: ArtistOption): boolean {
    return this.flatOptions()[this.activeIndex()] === option;
  }

  private add(id: string): void {
    if (!this.value().includes(id)) {
      this.valueChange.emit([...this.value(), id]);
    }
    this.query.set('');
    this.close();
    this.inputRef().nativeElement.focus();
  }

  private searchGroups(): OptionGroup[] {
    const query = referenceKey(this.query());
    const selected = new Set(this.value());
    const selectedStopifyIds = new Set(this.selected().map((artist) => artist.option?.id));
    const main = this.role() === 'main';

    const inUpload = this.draft
      .artists()
      .filter((artist) => !selected.has(artist.id) && artist.state !== 'unsure')
      .filter((artist) => !query || referenceKey(artist.name).includes(query))
      .map<ArtistOption>((artist) => {
        const notOwn = main && artist.option?.canUseAsMainArtist === false;
        return {
          key: `draft:${artist.id}`,
          label: artist.name,
          detail: notOwn ? "Not yours, so it can only be featured" : stateLabel(artist.state),
          disabled: notOwn,
          pick: () => this.add(artist.id),
        };
      });

    const inUploadStopifyIds = new Set(this.draft.artists().map((artist) => artist.option?.id));
    const onStopify = query
      ? this.results()
          .filter((option) => !selectedStopifyIds.has(option.id) && !inUploadStopifyIds.has(option.id))
          .map<ArtistOption>((option) => {
            const notOwn = main && !option.canUseAsMainArtist;
            return {
              key: `stopify:${option.id}`,
              label: option.name,
              detail: notOwn ? 'Not yours, so it can only be featured' : 'Artist on Stopify',
              disabled: notOwn,
              pick: () => this.add(this.draft.useExistingArtist(option)),
            };
          })
      : [];

    const name = cleanName(this.query());
    const alreadyNew = this.draft.artists().some((artist) => artist.state === 'new' && referenceKey(artist.name) === query);
    const create: ArtistOption[] =
      name && !alreadyNew
        ? [
            {
              key: 'create',
              label: `Create artist "${name}"`,
              detail: 'A new artist on Stopify',
              disabled: false,
              pick: () => this.add(this.draft.createArtist(name)),
            },
          ]
        : [];

    return [
      { heading: 'In this upload', options: inUpload },
      { heading: 'On Stopify', options: onStopify },
      { heading: '', options: create },
    ].filter((group) => group.options.length > 0);
  }

  private resolveGroups(artist: DraftArtist): OptionGroup[] {
    const main = this.role() === 'main';
    const settle = (choice: ImportArtistOptionDto | 'new') => {
      this.draft.resolveArtist(artist.id, choice);
      this.close();
      this.inputRef().nativeElement.focus();
    };
    return [
      {
        heading: `Who is "${artist.name}"?`,
        options: [
          ...artist.candidates.map<ArtistOption>((candidate) => ({
            key: `candidate:${candidate.id}`,
            label: candidate.name,
            detail:
              main && !candidate.canUseAsMainArtist ? 'On Stopify · not yours, so only as featured' : 'Artist on Stopify',
            disabled: main && !candidate.canUseAsMainArtist,
            pick: () => settle(candidate),
          })),
          {
            key: 'new',
            label: `Create artist "${artist.name}"`,
            detail: 'A new artist on Stopify',
            disabled: false,
            pick: () => settle('new'),
          },
        ],
      },
    ];
  }
}
