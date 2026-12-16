import { ChangeDetectionStrategy, Component } from '@angular/core';

/** YouTune Music's own mark: a red disc with a note, and the name. Not the YouTube logo. */
@Component({
  selector: 'app-youtune-logo',
  template: `
    <svg class="youtune-logo__mark" viewBox="0 0 24 24" aria-hidden="true">
      <circle cx="12" cy="12" r="12" fill="currentColor" />
      <path d="M10.4 6.6v7.7a2.6 2.6 0 1 0 1.7 2.4V9.9l4.3-1.2V5.4z" fill="#fff" />
    </svg>
    <span class="youtune-logo__name">YouTune<span class="youtune-logo__music"> Music</span></span>
  `,
  styles: `
    :host {
      align-items: center;
      color: var(--color-text);
      display: inline-flex;
      gap: 6px;
    }

    .youtune-logo__mark {
      color: var(--color-accent);
      height: 26px;
      width: 26px;
    }

    .youtune-logo__name {
      font-size: 1.15rem;
      font-weight: 700;
      letter-spacing: -0.04em;
      white-space: nowrap;
    }

    .youtune-logo__music {
      font-weight: 400;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class YoutuneLogo {}
