import { FileSizePipe } from './file-size.pipe';

describe('FileSizePipe', () => {
  it('picks the unit', () => {
    const pipe = new FileSizePipe();
    expect([0, 840_000, 999_900, 128_400_000, 1_440_000_000].map((bytes) => pipe.transform(bytes))).toEqual([
      '0 KB',
      '840 KB',
      '1 MB',
      '128 MB',
      '1.4 GB',
    ]);
  });
});
