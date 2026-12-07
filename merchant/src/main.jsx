import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import "./index.css";
import App from "./App.jsx";
import MerchantContextProvider from "./context/MerchantContext.jsx";

createRoot(document.getElementById("root")).render(
    <BrowserRouter>
        <MerchantContextProvider>
            <App />
        </MerchantContextProvider>
    </BrowserRouter>
);
