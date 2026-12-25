/** A look within a skin: a set of color tokens (styles/themes/_<skin>.scss, `[data-theme]`). */
export interface ThemeDefinition {
  /** Matches `:root[data-theme='…']` in the skin's theme file. */
  readonly id: string;
  /** Shown in the Theme menu. */
  readonly name: string;
  readonly scheme: 'dark' | 'light';
  /** The theme's `--color-bg`, for the status bar of phones. */
  readonly background: string;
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
  /**
   * The skin's own stylesheet bundle (angular.json, `inject: false`) with its themes and fonts.
   * Stopify's are in the main stylesheet, so it has none.
   */
  readonly stylesheet?: string;
  /**
   * The skin's own layout has a top bar with the account menu on phones. Without one (Stopify)
   * the Home page shows the avatar on phones, like Spotify's app.
   */
  readonly phoneTopBar?: boolean;
  /** What the skin calls the queue ("Playing Next" in Apple Music). Default: "Queue". */
  readonly queueTitle?: string;
  /** What the skin calls Home's shelf of recent plays ("Listen again" in YouTube Music). Default: "Recently played". */
  readonly recentlyPlayedTitle?: string;
  /** What the skin calls Home's shelf of mixes made for the user. Default: "Made for" with their name under it. */
  readonly mixesTitle?: string;
  /** What the skin calls those mixes; the daily ones get a number. Default: "Daily Mix 1", "On Repeat", "Discover Mix". */
  readonly mixNames?: { readonly daily: string; readonly onRepeat: string; readonly discover: string };
  /** The menu item that plays songs similar to one ("Start radio" in YouTube Music). Default: "Go to song radio". */
  readonly radioLabel?: string;
  /** The follow button on artist pages ("Subscribe" in YouTube Music). Default: "Follow" and "Following". */
  readonly followLabels?: { readonly follow: string; readonly following: string };
}

export type SkinId = 'stopify' | 'youtune' | 'appel';

export const DEFAULT_SKIN: SkinId = 'stopify';

export const SKINS: readonly SkinDefinition[] = [
  {
    id: 'stopify',
    name: 'Stopify',
    themes: [{ id: 'stopify-dark', name: 'Dark', scheme: 'dark', background: '#000000' }],
    defaultTheme: 'stopify-dark',
  },
  {
    id: 'youtune',
    name: 'YouTune Music',
    themes: [{ id: 'youtune-dark', name: 'Dark', scheme: 'dark', background: '#030303' }],
    defaultTheme: 'youtune-dark',
    stylesheet: 'skin-youtune.css',
    phoneTopBar: true,
    recentlyPlayedTitle: 'Listen again',
    mixesTitle: 'Mixed for you',
    mixNames: { daily: 'My Mix', onRepeat: 'Replay Mix', discover: 'Discover Mix' },
    radioLabel: 'Start radio',
    followLabels: { follow: 'Subscribe', following: 'Subscribed' },
  },
  {
    id: 'appel',
    name: 'Appel Music',
    themes: [
      { id: 'appel-light', name: 'Light', scheme: 'light', background: '#ffffff' },
      { id: 'appel-dark', name: 'Dark', scheme: 'dark', background: '#1f1f1f' },
    ],
    defaultTheme: 'appel-light',
    stylesheet: 'skin-appel.css',
    phoneTopBar: true,
    queueTitle: 'Playing Next',
    recentlyPlayedTitle: 'Recently Played',
    mixesTitle: 'Made for You',
    mixNames: { daily: 'Your Mix', onRepeat: 'Heavy Rotation Mix', discover: 'New Music Mix' },
    radioLabel: 'Create Station',
  },
];

export function findSkin(id: string | null | undefined): SkinDefinition | undefined {
  return SKINS.find((skin) => skin.id === id);
}
