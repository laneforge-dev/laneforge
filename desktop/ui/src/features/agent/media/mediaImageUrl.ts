import { requireClient } from "../../../state/stores";

const imageUrls = new Map<string, Promise<string>>();

export function loadMediaImageUrl(sessionId: string, mediaId: string): Promise<string> {
  const key = `${sessionId}/${mediaId}`;
  let url = imageUrls.get(key);
  if (!url) {
    try {
      url = requireClient()
        .getAgentMediaContent(sessionId, mediaId)
        .then((blob) => URL.createObjectURL(blob));
    } catch (error) {
      return Promise.reject(error);
    }
    url.catch(() => imageUrls.delete(key));
    imageUrls.set(key, url);
  }

  return url;
}
