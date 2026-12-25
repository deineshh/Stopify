import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  linkedSignal,
  model,
  output,
  viewChild,
} from '@angular/core';
import { CdkMenu, CdkMenuGroup, CdkMenuItemRadio, CdkMenuTrigger } from '@angular/cdk/menu';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TRACK_SORTS, TrackSort, TrackSortField } from '@data/models/track-sort';

/** Searching, sorting and the look of a list of songs, at the right end of a page's buttons. */
@Component({
  selector: 'app-track-list-tools',
  imports: [CdkMenu, CdkMenuGroup, CdkMenuItemRadio, CdkMenuTrigger, FaIconComponent],
  templateUrl: './track-list-tools.html',
  styleUrl: './track-list-tools.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TrackListTools {
  /** What's searched, e.g. "playlist". */
  readonly thing = input.required<string>();
  readonly query = model.required<string>();
  readonly compact = model.required<boolean>();
  readonly sort = input.required<TrackSort>();
  /** The user chose this one from the menu. */
  readonly sortBy = output<TrackSortField>();

  private readonly injector = inject(Injector);
  private readonly field = viewChild<ElementRef<HTMLInputElement>>('field');

  protected readonly sorts = TRACK_SORTS;
  protected readonly sortLabel = computed(() => TRACK_SORTS.find(({ id }) => id === this.sort().field)?.label);
  /** Open while there's a search, and until the empty field is left. */
  protected readonly searching = linkedSignal<string, boolean>({
    source: this.query,
    computation: (query, previous) => query !== '' || !!previous?.value,
  });

  protected openSearch(): void {
    this.searching.set(true);
    afterNextRender(() => this.field()?.nativeElement.focus(), { injector: this.injector });
  }

  protected closeIfEmpty(): void {
    if (!this.query()) {
      this.searching.set(false);
    }
  }

  protected clear(): void {
    this.query.set('');
    this.searching.set(false);
  }
}
