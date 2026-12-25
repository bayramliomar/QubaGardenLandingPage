import { useEffect, useState } from "react";
import { CalendarDays, ChartLine, History, Images, LogOut, Type } from "lucide-react";
import { api, ApiError, setSignedOutHandler } from "./api";
import { CalendarPage } from "./pages/CalendarPage";
import { ContentPage } from "./pages/ContentPage";
import { HistoryPage } from "./pages/HistoryPage";
import { SetupPage } from "./pages/SetupPage";
import { SignInPage } from "./pages/SignInPage";
import { StatsPage } from "./pages/StatsPage";
import { TextsPage } from "./pages/TextsPage";
import { Button, Notice } from "./ui";

const TABS = [
  { id: "content", label: "Şəkil və video", icon: Images },
  { id: "texts", label: "Mətnlər", icon: Type },
  { id: "calendar", label: "Təqvim", icon: CalendarDays },
  { id: "stats", label: "Statistika", icon: ChartLine },
  { id: "history", label: "Tarixçə", icon: History },
] as const;

type Tab = (typeof TABS)[number]["id"];
type Access = "checking" | "signedOut" | "signedIn" | "offline";

export function App() {
  const [access, setAccess] = useState<Access>("checking");
  const [tab, setTab] = useState<Tab>("content");
  const [unsaved, setUnsaved] = useState(false);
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

  if (isSetup) return <SetupPage />;
  if (access === "checking") return <p className="p-8 text-center text-soft">Yüklənir…</p>;
  if (access === "offline") return <div className="mx-auto max-w-md p-8"><Notice tone="error">Serverə qoşulmaq olmadı. Səhifəni yeniləyin.</Notice></div>;
  if (access === "signedOut") return <SignInPage onSignedIn={() => setAccess("signedIn")} />;

  const canLeave = () => !unsaved || window.confirm("Yadda saxlanmamış dəyişiklik var. Çıxsanız itəcək.");
  const leave = (action: () => Promise<void>) => {
    if (!canLeave()) return;
    action().then(() => { setUnsaved(false); setAccess("signedOut"); }, () => setAccess("offline"));
  };

  return (
    <>
      <header className="sticky top-0 z-10 border-b border-line bg-white">
        <div className="mx-auto flex max-w-5xl flex-wrap items-center gap-x-6 px-4">
          <span className="py-3 font-serif text-lg text-forest">Quba Garden</span>
          <nav className="order-last flex w-full gap-1 overflow-x-auto sm:order-none sm:w-auto">
            {TABS.map(({ id, label, icon: Icon }) => (
              <button key={id} type="button" aria-current={tab === id ? "page" : undefined}
                onClick={() => { if (tab !== id && canLeave()) { setUnsaved(false); setTab(id); } }}
                className={`flex min-h-12 items-center gap-2 whitespace-nowrap border-b-2 px-3 text-sm font-medium ${tab === id ? "border-forest text-forest" : "border-transparent text-soft hover:text-ink"}`}>
                <Icon className="size-4" aria-hidden />{label}
              </button>
            ))}
          </nav>
          <button type="button" onClick={() => leave(api.signOut)} className="ml-auto flex min-h-11 items-center gap-2 text-sm text-soft hover:text-ink">
            <LogOut className="size-4" aria-hidden />Çıxış
          </button>
        </div>
      </header>
      <main className="mx-auto max-w-5xl px-4 py-6">
        {tab === "content" && <ContentPage onUnsavedChange={setUnsaved} />}
        {tab === "texts" && <TextsPage onUnsavedChange={setUnsaved} />}
        {tab === "calendar" && <CalendarPage />}
        {tab === "stats" && <StatsPage />}
        {tab === "history" && (
          <HistoryPage>
            <Button onClick={() => leave(api.signOutEverywhere)}>Bütün cihazlardan çıx</Button>
          </HistoryPage>
        )}
      </main>
    </>
  );
}
