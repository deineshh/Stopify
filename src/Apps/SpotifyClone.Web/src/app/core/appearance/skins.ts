/** A look within a skin: a set of color tokens (styles/themes/_<skin>.scss, `[data-theme]`). */
export interface ThemeDefinition {
  /** Matches `:root[data-theme='…']` in the skin's theme file. */
  readonly id: string;
  /** Shown in the Theme menu. */
  readonly name: string;
  readonly scheme: 'dark' | 'light';
}

/**
 * A layout: the frame around the pages, the player and the building blocks' shapes.
 * Pages are shared; anything a skin doesn't replace falls back to Stopify's.
 */
export interface SkinDefinition {
  readonly id: SkinId;
  /** Shown in the Skin menu. */
  readonly name: string;
  readonly themes: readonly ThemeDefinition[];
  readonly defaultTheme: string;
}

export type SkinId = 'stopify';

export const DEFAULT_SKIN: SkinId = 'stopify';

export const SKINS: readonly SkinDefinition[] = [
  {
    id: 'stopify',
    name: 'Stopify',
    themes: [{ id: 'stopify-dark', name: 'Dark', scheme: 'dark' }],
    defaultTheme: 'stopify-dark',
  },
];

export function findSkin(id: string | null | undefined): SkinDefinition | undefined {
  return SKINS.find((skin) => skin.id === id);
}
