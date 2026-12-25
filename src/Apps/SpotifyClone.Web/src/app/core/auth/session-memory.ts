import { CurrentUser } from './auth.models';

const LAST_USER_KEY = 'stopify.lastUser';
const LOGGED_OUT_KEY = 'stopify.loggedOut';

/** Who's logged in on this device. */
export interface LastUser {
  user: CurrentUser;
  isPremium: boolean;
}

/**
 * What this device knows about the session without asking the API (its cookie can't be read
 * here), so the app works without a connection too. There's nothing secret in it.
 */
export const sessionMemory = {
  lastUser(): LastUser | null {
    try {
      return JSON.parse(globalThis.localStorage?.getItem(LAST_USER_KEY) ?? 'null') as LastUser | null;
    } catch {
      return null;
    }
  },

  setLastUser(lastUser: LastUser | null): void {
    store(LAST_USER_KEY, lastUser && JSON.stringify(lastUser));
  },

  /** The user has logged out without a connection: the API doesn't know yet. */
  owesLogout(): boolean {
    try {
      return globalThis.localStorage?.getItem(LOGGED_OUT_KEY) === 'true';
    } catch {
      return false;
    }
  },

  setOwesLogout(owes: boolean): void {
    store(LOGGED_OUT_KEY, owes ? 'true' : null);
  },
};

function store(key: string, value: string | null): void {
  try {
    if (value === null) {
      globalThis.localStorage?.removeItem(key);
    } else {
      globalThis.localStorage?.setItem(key, value);
    }
  } catch {
    // Storage full or blocked: it just isn't remembered.
  }
}
