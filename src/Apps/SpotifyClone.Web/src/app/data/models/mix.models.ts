import type { SkinDefinition } from '@core/appearance/skins';
import { CoverLabel, EntityRef, Track } from './catalog.models';

export type MixType = 'daily' | 'onRepeat' | 'discover';

/** A mix made for the user. The skin says what it's called (`mixName`). */
export interface Mix {
  id: string;
  type: MixType;
  /** Counts the mixes of the same type, from 1. */
  number: number;
  /** Some of the artists in it. */
  artists: readonly EntityRef[];
  cover: string;
}

/** A mix's page. */
export interface MixView extends Mix {
  tracks: readonly Track[];
  totalDurationSeconds: number;
}

const DEFAULT_NAMES: Record<MixType, string> = { daily: 'Daily Mix', onRepeat: 'On Repeat', discover: 'Discover Mix' };

const DAILY_COLORS: readonly string[] = ['#1e8a5a', '#b3541e', '#6d3fc0', '#a3265f', '#2265b5', '#8a6d14'];
const COLORS: Record<Exclude<MixType, 'daily'>, string> = { onRepeat: '#c0302c', discover: '#0f6f7c' };

/** "Daily Mix 2", "On Repeat", ... */
export function mixName(mix: Pick<Mix, 'type' | 'number'>, skin: SkinDefinition): string {
  const name = (skin.mixNames ?? DEFAULT_NAMES)[mix.type];
  return mix.type === 'daily' ? `${name} ${mix.number}` : name;
}

/** The mix's name on its cover, which is an album's otherwise. */
export function mixLabel(mix: Pick<Mix, 'type' | 'number'>, skin: SkinDefinition): CoverLabel {
  return {
    text: mixName(mix, skin),
    color: mix.type === 'daily' ? DAILY_COLORS[(mix.number - 1) % DAILY_COLORS.length] : COLORS[mix.type],
  };
}

/** "Repsaj, Kordhell and more" */
export function mixArtists({ artists }: Pick<Mix, 'artists'>): string {
  return `${artists.map((artist) => artist.name).join(', ')} and more`;
}
