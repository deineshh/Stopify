import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** A setting that's on or off: what it is, what it does and a switch. The whole row can be clicked. */
@Component({
  selector: 'app-switch-row',
  template: `
    <button
      class="switch-row"
      type="button"
      role="switch"
      [disabled]="disabled()"
      [attr.aria-checked]="checked()"
      (click)="toggled.emit()"
    >
      <span class="switch-row__text">
        <span class="switch-row__title">{{ label() }}</span>
        <span class="switch-row__hint">{{ hint() }}</span>
      </span>
      <span class="switch" aria-hidden="true"></span>
    </button>
  `,
  styleUrl: './switch-row.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SwitchRow {
  readonly label = input.required<string>();
  readonly hint = input.required<string>();
  readonly checked = input.required<boolean>();
  readonly disabled = input(false);
  readonly toggled = output<void>();
}
