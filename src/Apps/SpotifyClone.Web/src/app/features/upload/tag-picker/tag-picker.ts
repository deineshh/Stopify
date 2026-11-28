import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { CdkConnectedOverlay, CdkOverlayOrigin, ConnectedPosition } from '@angular/cdk/overlay';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { TagOption, referenceKey } from '@data/models/ingestion.models';

const PANEL_POSITIONS: ConnectedPosition[] = [
  { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 4 },
  { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -4 },
];

/**
 * Picks several genres or moods from Stopify's fixed list, as chips. Typing filters the list;
 * nothing new can be created here (genres and moods are managed by admins).
 */
@Component({
  selector: 'app-tag-picker',
  imports: [FaIconComponent, CdkConnectedOverlay, CdkOverlayOrigin],
  templateUrl: './tag-picker.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'tag-picker' },
})
export class TagPicker {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Selected option ids. */
  readonly value = input.required<readonly string[]>();
  readonly options = input.required<readonly TagOption[]>();
  readonly label = input.required<string>();
  readonly placeholder = input('Choose');
  /** "genres" / "moods", for the empty-list message. */
  readonly noun = input('options');
  readonly invalid = input(false);
  readonly valueChange = output<string[]>();

  private readonly inputRef = viewChild.required<ElementRef<HTMLInputElement>>('field');

  protected readonly positions = PANEL_POSITIONS;
  protected readonly query = signal('');
  protected readonly isOpen = signal(false);
  protected readonly activeIndex = signal(-1);
  protected readonly panelWidth = signal(0);

  protected readonly selected = computed(() => {
    const byId = new Map(this.options().map((option) => [option.id, option]));
    return this.value()
      .map((id) => byId.get(id))
      .filter((option): option is TagOption => !!option);
  });

  protected readonly available = computed(() => {
    const query = referenceKey(this.query());
    const selected = new Set(this.value());
    return this.options().filter(
      (option) => !selected.has(option.id) && (!query || referenceKey(option.name).includes(query)),
    );
  });

  protected open(): void {
    this.panelWidth.set(this.host.nativeElement.getBoundingClientRect().width);
    this.isOpen.set(true);
    this.activeIndex.set(-1);
  }

  protected close(): void {
    this.isOpen.set(false);
    this.query.set('');
    this.activeIndex.set(-1);
  }

  protected onInput(value: string): void {
    this.query.set(value);
    this.activeIndex.set(value.trim() ? 0 : -1);
    if (!this.isOpen()) {
      this.open();
    }
  }

  protected pick(option: TagOption): void {
    this.valueChange.emit([...this.value(), option.id]);
    this.query.set('');
    this.activeIndex.set(-1);
    this.inputRef().nativeElement.focus();
  }

  protected remove(id: string): void {
    this.valueChange.emit(this.value().filter((value) => value !== id));
  }

  protected onKeydown(event: KeyboardEvent): void {
    const options = this.available();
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
        const option = options[this.activeIndex()];
        if (option) {
          event.preventDefault();
          this.pick(option);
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
}
