import { useEffect, useState, type ReactNode } from "react";
import { BookOpenCheck, CalendarDays, ChartLine, History, House, Images, LogOut, MessageCircle, Type } from "lucide-react";
import { api, ApiError, setSignedOutHandler } from "./api";
import { language, restoreLanguage, setLanguage, t, type Language } from "./i18n";
import { LanguageSwitch } from "./LanguageSwitch";
import { AssistantPage } from "./pages/AssistantPage";
import { BookingsPage } from "./pages/BookingsPage";
import { CalendarPage } from "./pages/CalendarPage";
import { ContentPage } from "./pages/ContentPage";
import { HistoryPage } from "./pages/HistoryPage";
import { ModelPage } from "./pages/ModelPage";
import { SetupPage } from "./pages/SetupPage";
import { SignInPage } from "./pages/SignInPage";
import { StatsPage } from "./pages/StatsPage";
import { TextsPage } from "./pages/TextsPage";
import { Button, Notice } from "./ui";

const TABS = [
  { id: "content", label: "Şəkil və video", icon: Images },
  { id: "texts", label: "Mətnlər", icon: Type },
  { id: "model", label: "3D ev", icon: House },
  { id: "assistant", label: "Söhbət botu", icon: MessageCircle },
  { id: "calendar", label: "Təqvim", icon: CalendarDays },
  { id: "bookings", label: "Rezervasiyalar", icon: BookOpenCheck },
  { id: "stats", label: "Statistika", icon: ChartLine },
  { id: "history", label: "Tarixçə", icon: History },
] as const;

restoreLanguage();

type Tab = (typeof TABS)[number]["id"];
type Access = "checking" | "signedOut" | "signedIn" | "offline";

export function App() {
  const [access, setAccess] = useState<Access>("checking");
  const [tab, setTab] = useState<Tab>("content");
  const [unsaved, setUnsaved] = useState(false);
  const [shownLanguage, setShownLanguage] = useState(language);
  const isSetup = window.location.pathname === "/setup";

  useEffect(() => {
    setSignedOutHandler(() => setAccess("signedOut"));
    if (isSetup) return;
    api.isSignedIn().then(
      () => setAccess("signedIn"),
      error => setAccess(error instanceof ApiError && error.status === 401 ? "signedOut" : "offline"),
    );
  }, [isSetup]);

  useEffect(() => {
    if (!unsaved) return;
    const warn = (event: BeforeUnloadEvent) => event.preventDefault();
    window.addEventListener("beforeunload", warn);
    return () => window.removeEventListener("beforeunload", warn);
  }, [unsaved]);

  const switchLanguage = (next: Language) => { setLanguage(next); setShownLanguage(next); };
  const languageSwitch = <LanguageSwitch value={shownLanguage} onChange={switchLanguage} />;
  const withSwitch = (page: ReactNode) => <><div className="absolute right-4 top-2">{languageSwitch}</div>{page}</>;

  if (isSetup) return withSwitch(<SetupPage />);
  if (access === "checking") return <p className="p-8 text-center text-soft">{t("Yüklənir…")}</p>;
  if (access === "offline") return <div className="mx-auto max-w-md p-8"><Notice tone="error">{t("Serverə qoşulmaq olmadı. Səhifəni yeniləyin.")}</Notice></div>;
  if (access === "signedOut") return withSwitch(<SignInPage onSignedIn={() => setAccess("signedIn")} />);

  const canLeave = () => !unsaved || window.confirm(t("Yadda saxlanmamış dəyişiklik var. Çıxsanız itəcək."));
  const leave = (action: () => Promise<void>) => {
    if (!canLeave()) return;
    action().then(() => { setUnsaved(false); setAccess("signedOut"); }, () => setAccess("offline"));
  };

  return (
    <>
      <header className="sticky top-0 z-10 border-b border-line bg-white">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center gap-x-4 px-4">
          <span className="flex items-center gap-2 py-2 font-serif text-lg text-forest"><img src="/logo.svg" alt="" className="size-8" />Quba Garden</span>
          <nav className="order-last flex w-full gap-1 overflow-x-auto sm:order-none sm:w-auto">
            {TABS.map(({ id, label, icon: Icon }) => (
              <button key={id} type="button" aria-current={tab === id ? "page" : undefined}
                onClick={() => { if (tab !== id && canLeave()) { setUnsaved(false); setTab(id); } }}
                className={`flex min-h-12 items-center gap-2 whitespace-nowrap border-b-2 px-2.5 text-sm font-medium ${tab === id ? "border-forest text-forest" : "border-transparent text-soft hover:text-ink"}`}>
                <Icon className="size-4" aria-hidden />{t(label)}
              </button>
            ))}
          </nav>
          <div className="ml-auto">{languageSwitch}</div>
          <button type="button" onClick={() => leave(api.signOut)} className="flex min-h-11 items-center gap-2 text-sm text-soft hover:text-ink">
            <LogOut className="size-4" aria-hidden />{t("Çıxış")}
          </button>
        </div>
      </header>
      <main className="mx-auto max-w-5xl px-4 py-6">
        {tab === "content" && <ContentPage onUnsavedChange={setUnsaved} />}
        {tab === "texts" && <TextsPage onUnsavedChange={setUnsaved} />}
        {tab === "model" && <ModelPage onUnsavedChange={setUnsaved} />}
        {tab === "assistant" && <AssistantPage onUnsavedChange={setUnsaved} />}
        {tab === "calendar" && <CalendarPage />}
        {tab === "bookings" && <BookingsPage />}
        {tab === "stats" && <StatsPage />}
        {tab === "history" && (
          <HistoryPage>
            <Button onClick={() => leave(api.signOutEverywhere)}>{t("Bütün cihazlardan çıx")}</Button>
          </HistoryPage>
        )}
      </main>
    </>
  );
}
