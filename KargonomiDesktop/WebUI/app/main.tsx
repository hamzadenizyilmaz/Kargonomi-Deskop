import { config } from '@fortawesome/fontawesome-svg-core';
import '@fortawesome/fontawesome-svg-core/styles.css';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './App';
import './styles/app.css';
import { reportError } from './ui/ErrorBoundary';

// CSP satır içi stile izin vermez.
config.autoAddCss = false;

const location = () => window.location.hash.replace(/^#/, '').replace(/\?.*$/, '');
window.addEventListener('error', (event) => reportError(event.error, location()));
window.addEventListener('unhandledrejection', (event) => reportError(event.reason, location()));

const root = document.getElementById('root');
if (root) {
  createRoot(root).render(
    <StrictMode>
      <App />
    </StrictMode>,
  );
}
