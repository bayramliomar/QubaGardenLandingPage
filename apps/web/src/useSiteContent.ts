import { useEffect, useState } from "react";
import { fetchContent, loadCachedContent } from "@/media";

/** What the panel changed: the last known at once, the newest when it comes. */
export function useSiteContent() {
  const [content, setContent] = useState(loadCachedContent);
  useEffect(() => {
    let current = true;
    const refresh = () => {
      if (document.hidden) return;
      void fetchContent().then(fresh => { if (current && fresh) setContent(fresh); });
    };
    refresh();
    document.addEventListener('visibilitychange', refresh);
    return () => { current = false; document.removeEventListener('visibilitychange', refresh); };
  }, []);
  return content;
}
