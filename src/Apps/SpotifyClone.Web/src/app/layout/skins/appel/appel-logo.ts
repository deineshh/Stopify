import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Appel Music's own mark: a red rounded square with a note, and the name. No apple shape. */
@Component({
  selector: 'app-appel-logo',
  template: `
    <svg class="appel-logo__mark" viewBox="0 0 24 24" aria-hidden="true">
      <rect width="24" height="24" rx="6" fill="currentColor" />
      <path d="M15.8 5.2 9.6 6.6v8.1a2.5 2.5 0 1 0 1.6 2.3V9.8l4.6-1v4.7a2.5 2.5 0 1 0 1.6 2.3V5z" fill="#fff" />
    </svg>
    <span class="appel-logo__name">Appel Music</span>
  `,
  styles: `
    :host {
      align-items: center;
      color: var(--color-text);
      display: inline-flex;
      gap: 8px;
    }

    .appel-logo__mark {
      color: var(--color-accent);
      height: 26px;
      width: 26px;
    }

    .appel-logo__name {
      font-size: 1.2rem;
      font-weight: 700;
      letter-spacing: -0.03em;
      white-space: nowrap;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppelLogo {}
