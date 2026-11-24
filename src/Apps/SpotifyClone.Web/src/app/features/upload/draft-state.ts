import { DraftState } from '@data/models/ingestion.models';

/** The chip icon for an artist's or album's state: ✓ on Stopify, + new, ! unsure. */
export function stateIcon(state: DraftState): string {
  switch (state) {
    case 'existing':
      return 'check';
    case 'new':
      return 'plus';
    default:
      return 'exclamation';
  }
}

export function stateLabel(state: DraftState): string {
  switch (state) {
    case 'existing':
      return 'On Stopify';
    case 'new':
      return 'New, will be created';
    default:
      return 'Similar to something on Stopify: choose';
  }
}
