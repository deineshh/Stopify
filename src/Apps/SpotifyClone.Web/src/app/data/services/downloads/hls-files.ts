/** The files that an HLS playlist needs: its header (`EXT-X-MAP`) and the pieces of the song, as paths. */
export function hlsFiles(playlist: string, playlistUrl: string): string[] {
  const base = new URL(playlistUrl, 'http://stopify');
  const uris = playlist.split(/\r?\n/).flatMap((line) => {
    if (line.startsWith('#EXT-X-MAP')) {
      return /URI="([^"]+)"/.exec(line)?.[1] ?? [];
    }
    return line === '' || line.startsWith('#') ? [] : line;
  });
  return [...new Set(uris.map((uri) => new URL(uri, base).pathname))];
}
