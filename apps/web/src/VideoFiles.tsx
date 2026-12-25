import { useState } from "react";
import type { SiteMedia } from "@/media";
import { currentScreen, videoSources, videoType } from "@/videoSources";

/** Put inside a `<video>`: the files it may play, best for this screen first. */
export function VideoFiles({ video, whole, onFail }: { video: SiteMedia; whole?: boolean; onFail?: () => void }) {
  // Chosen once: turning the phone must not download the video again.
  const [files] = useState(() => videoSources(video, { ...currentScreen(), whole }));
  return files.map((url, index) => (
    <source key={url} src={url} type={videoType(url)} onError={index === files.length - 1 ? onFail : undefined} />
  ));
}
