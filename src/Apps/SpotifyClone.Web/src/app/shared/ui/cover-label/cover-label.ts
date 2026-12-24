import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CoverLabel as CoverLabelModel } from '@data/models/catalog.models';

/** A name on top of a cover (mixes). Its parent is positioned and says how round the corners are. */
@Component({
  selector: 'app-cover-label',
  template: `<span class="cover-label__text">{{ label().text }}</span>`,
  styleUrl: './cover-label.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'cover-label', '[style.--cover-label-color]': 'label().color' },
})
export class CoverLabel {
  readonly label = input.required<CoverLabelModel>();
}
