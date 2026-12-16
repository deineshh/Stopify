import { DOCUMENT, Injectable, PLATFORM_ID, REQUEST, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { DEFAULT_SKIN, SKINS, SkinDefinition, SkinId, ThemeDefinition, findSkin } from './skins';

const STORAGE_KEY = 'stopify.appearance';
/** Read by the server renderer, so the first HTML already has the right skin (no flash). */
const COOKIE_NAME = 'stopify-appearance';
const COOKIE_MAX_AGE = 60 * 60 * 24 * 365;

interface SavedAppearance {
  skin: SkinId;
  /** The last theme used in each skin: switching skins back and forth keeps it. */
  themes: Partial<Record<SkinId, string>>;
}

/**
 * The skin and theme of this device. They're set as `data-skin` / `data-theme` on <html>,
 * where the skin and theme stylesheets pick them up. Saved per device: in localStorage,
 * plus a cookie for the server renderer.
 */
@Injectable({ providedIn: 'root' })
export class AppearanceStore {
  private readonly document = inject(DOCUMENT);
  private readonly request = inject(REQUEST, { optional: true });
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  /** Other windows showing this app (the miniplayer), kept in step with this one. */
  private readonly documents = new Set<Document>([this.document]);

  private readonly saved = signal<SavedAppearance>(this.restore());

  readonly skins = SKINS;
  readonly skin = computed<SkinDefinition>(() => findSkin(this.saved().skin) ?? findSkin(DEFAULT_SKIN)!);
  readonly theme = computed<ThemeDefinition>(() => {
    const skin = this.skin();
    const id = this.saved().themes[skin.id];
    return skin.themes.find((theme) => theme.id === id) ?? skin.themes.find((t) => t.id === skin.defaultTheme)!;
  });

  constructor() {
    this.apply();
  }

  setSkin(id: SkinId): void {
    if (!findSkin(id) || id === this.skin().id) {
      return;
    }
    this.saved.update((saved) => ({ ...saved, skin: id }));
    this.save();
  }

  setTheme(id: string): void {
    const skin = this.skin();
    if (!skin.themes.some((theme) => theme.id === id) || id === this.theme().id) {
      return;
    }
    this.saved.update((saved) => ({ ...saved, themes: { ...saved.themes, [skin.id]: id } }));
    this.save();
  }

  /** Gives another window (the miniplayer) the same skin and theme until `detach`. */
  attach(document: Document): void {
    this.documents.add(document);
    this.applyTo(document);
  }

  detach(document: Document): void {
    if (document !== this.document) {
      this.documents.delete(document);
    }
  }

  private save(): void {
    this.apply();
    if (!this.isBrowser) {
      return;
    }
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(this.saved()));
    } catch {
      // Storage can be unavailable (private mode, quota): the cookie still remembers the choice.
    }
    this.document.cookie =
      `${COOKIE_NAME}=${encodeURIComponent(`${this.skin().id}:${this.theme().id}`)}; ` +
      `Path=/; Max-Age=${COOKIE_MAX_AGE}; SameSite=Lax`;
  }

  private apply(): void {
    for (const document of this.documents) {
      this.applyTo(document);
    }
  }

  private applyTo(document: Document): void {
    document.documentElement.setAttribute('data-skin', this.skin().id);
    document.documentElement.setAttribute('data-theme', this.theme().id);
  }

  private restore(): SavedAppearance {
    const fallback: SavedAppearance = { skin: DEFAULT_SKIN, themes: {} };
    if (this.isBrowser) {
      try {
        const raw = localStorage.getItem(STORAGE_KEY);
        if (raw) {
          const parsed = JSON.parse(raw) as Partial<SavedAppearance>;
          if (findSkin(parsed.skin)) {
            return { skin: parsed.skin!, themes: { ...parsed.themes } };
          }
        }
      } catch {
        // Corrupt or inaccessible storage: try the cookie.
      }
    }
    const cookie = readCookie(this.isBrowser ? this.document.cookie : this.request?.headers.get('cookie'));
    return cookie ?? fallback;
  }
}

function readCookie(header: string | null | undefined): SavedAppearance | null {
  const value = header
    ?.split(';')
    .map((part) => part.trim())
    .find((part) => part.startsWith(`${COOKIE_NAME}=`))
    ?.slice(COOKIE_NAME.length + 1);
  if (!value) {
    return null;
  }
  const [skinId, themeId] = decodeURIComponent(value).split(':');
  const skin = findSkin(skinId);
  return skin ? { skin: skin.id, themes: themeId ? { [skin.id]: themeId } : {} } : null;
}
