import { describeDevice } from './device-info';

describe('describeDevice', () => {
  const windowsChrome =
    'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36';
  const macSafari =
    'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15';

  it.each([
    [windowsChrome, 'Chrome on Windows', 'computer'],
    [windowsChrome + ' Edg/131.0', 'Edge on Windows', 'computer'],
    ['Mozilla/5.0 (Macintosh; Intel Mac OS X 14.0; rv:132.0) Gecko/20100101 Firefox/132.0', 'Firefox on macOS', 'computer'],
    [
      'Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1',
      'Safari on iOS',
      'smartphone',
    ],
    [
      'Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Mobile Safari/537.36',
      'Chrome on Android',
      'smartphone',
    ],
    [
      'Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36',
      'Chrome on Android',
      'tablet',
    ],
    ['', 'Web browser', 'computer'],
  ])('%s', (userAgent, name, type) => {
    expect(describeDevice(userAgent)).toEqual({ name, type });
  });

  it('tells an iPad from a Mac by its touch screen', () => {
    expect(describeDevice(macSafari, 0)).toEqual({ name: 'Safari on macOS', type: 'computer' });
    expect(describeDevice(macSafari, 5)).toEqual({ name: 'Safari on iPadOS', type: 'tablet' });
  });
});
