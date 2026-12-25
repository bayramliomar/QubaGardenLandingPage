import { useCallback, useEffect, useMemo, useState } from "react";
import { HouseModel } from "../../../web/src/HouseModel";
import { translate } from "../../../web/src/siteTexts";
import { api, messageOf, type Texts, type TextValues } from "../api";
import { language, t, type Language } from "../i18n";
import { LanguageSwitch } from "../LanguageSwitch";
import { isOnModel, textGroups } from "../siteTexts";
import { Notice } from "../ui";
import { GroupEditor } from "./TextsPage";

/** The site's own 3D house beside the words written on it. */
export function ModelPage({ onUnsavedChange }: { onUnsavedChange: (unsaved: boolean) => void }) {
  const [saved, setSaved] = useState<Texts | null>(null);
  const [error, setError] = useState("");
  const [shown, setShown] = useState<Language>(language);

  const load = useCallback(() => api.texts().then(
    texts => setSaved(texts.find(({ group }) => group === "floors") ?? null), reason => setError(messageOf(reason))), []);
  useEffect(() => { void load(); }, [load]);
  const markDirty = useCallback((_: unknown, isDirty: boolean) => onUnsavedChange(isDirty), [onUnsavedChange]);

  const floors = textGroups().find(({ key }) => key === "floors")!;
  const info = { ...floors, title: t("3D ev"), hint: t("3D evin üstündəki yazılar. Dəyişən kimi modeldə görünür, saytda isə saxlayandan sonra.") };

  return (
    <div className="space-y-4">
      {error && <Notice tone="error">{error}</Notice>}
      {saved && (
        <GroupEditor info={info} saved={saved} isShown={isOnModel} language={shown} onSaved={load} onDirtyChange={markDirty}
          preview={values => (
            <>
              <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
                <p className="text-sm text-soft">{t("Mərtəbə və otaq adları saytın başqa yerlərində də dəyişir.")}</p>
                <LanguageSwitch value={shown} onChange={setShown} />
              </div>
              <Preview lang={shown} values={values} />
            </>
          )} />
      )}
    </div>
  );
}

function Preview({ lang, values }: { lang: Language; values: TextValues }) {
  const { floors } = useMemo(() => translate(lang, values), [lang, values]);
  // Pressing a floor on the model leads to its name among the boxes.
  const goToName = (floor: "floor1" | "floor2") =>
    document.querySelector<HTMLElement>(`[data-path="floors.${floor}.title"] textarea`)?.focus();
  return (
    <HouseModel lang={lang} names={floors.model} floors={floors} onSelect={goToName} still
      fallback={<Notice tone="info">{t("3D ev bu brauzerdə açılmır. Yazıları yenə dəyişə bilərsiniz.")}</Notice>} />
  );
}
