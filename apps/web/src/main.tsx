import { createRoot } from "react-dom/client";
import App from "./App";
import "./index.css";
import { countVisit } from "./visits";

createRoot(document.getElementById("root")!).render(<App />);
countVisit();
