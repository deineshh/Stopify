import { hlsFiles } from './hls-files';

describe('hlsFiles', () => {
  it('lists the header and the pieces, next to the playlist', () => {
    const playlist = [
      '#EXTM3U',
      '#EXT-X-MAP:URI="1/init.mp4"',
      '#EXTINF:9.98,',
      '#EXT-X-PROGRAM-DATE-TIME:2026-12-25T02:28:37.000+0200',
      '1/chunk_001.m4s',
      '#EXTINF:4.00,',
      '1/chunk_002.m4s',
      '#EXT-X-ENDLIST',
      '',
    ].join('\r\n');
    expect(hlsFiles(playlist, '/audio/a1/media_1.m3u8')).toEqual([
      '/audio/a1/1/init.mp4',
      '/audio/a1/1/chunk_001.m4s',
      '/audio/a1/1/chunk_002.m4s',
    ]);
  });
});
