/** When to refresh: the `exp` claim (seconds since epoch). Returns `null` if the token can't be read. */
export function jwtExpiry(token: string): Date | null {
  const exp = readClaims(token)?.['exp'];
  return typeof exp === 'number' ? new Date(exp * 1000) : null;
}

/** Whether the user has Premium. Someone who never had it has no such claim. */
export function jwtIsPremium(token: string): boolean {
  return readClaims(token)?.['subscription_level'] === 'premium';
}

/** Reads the claims of a JWT without verifying it: that's up to the API. */
function readClaims(token: string): Record<string, unknown> | null {
  const payload = token.split('.')[1];
  if (!payload) {
    return null;
  }
  try {
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(payload.length / 4) * 4, '=');
    return JSON.parse(atob(base64)) as Record<string, unknown>;
  } catch {
    return null;
  }
}
