import { InjectionToken } from '@angular/core';

export type DeviceType = 'computer' | 'smartphone' | 'tablet';

/** How this browser introduces itself to the user's other devices. */
export interface DeviceInfo {
  name: string;
  type: DeviceType;
}

export const DEVICE_INFO = new InjectionToken<DeviceInfo>('DEVICE_INFO', {
  providedIn: 'root',
  factory: () =>
    typeof navigator === 'undefined' ? describeDevice('') : describeDevice(navigator.userAgent, navigator.maxTouchPoints),
});

/** "Chrome on Windows", from the user agent (the order matters: Edge and Opera also say Chrome). */
export function describeDevice(userAgent: string, touchPoints = 0): DeviceInfo {
  const browsers: [RegExp, string][] = [
    [/Edg\//, 'Edge'],
    [/OPR\/|Opera/, 'Opera'],
    [/Firefox\//, 'Firefox'],
    [/Chrome\/|CriOS/, 'Chrome'],
    [/Safari\//, 'Safari'],
  ];
  const systems: [RegExp, string][] = [
    [/Windows/, 'Windows'],
    [/Android/, 'Android'],
    [/iPhone|iPad|iPod/, 'iOS'],
    [/CrOS/, 'ChromeOS'],
    [/Mac OS X|Macintosh/, 'macOS'],
    [/Linux/, 'Linux'],
  ];
  // An iPad says it's a Mac, but Macs have no touch screen.
  const iPad = /iPad/.test(userAgent) || (/Macintosh/.test(userAgent) && touchPoints > 1);
  const browser = browsers.find(([pattern]) => pattern.test(userAgent))?.[1] ?? 'Web browser';
  const system = iPad ? 'iPadOS' : systems.find(([pattern]) => pattern.test(userAgent))?.[1];
  return { name: system ? `${browser} on ${system}` : browser, type: deviceType(userAgent, iPad) };
}

function deviceType(userAgent: string, iPad: boolean): DeviceType {
  if (/iPhone|iPod|Mobile/.test(userAgent) && !iPad) {
    return 'smartphone';
  }
  return iPad || /Android/.test(userAgent) ? 'tablet' : 'computer';
}
