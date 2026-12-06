import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router';
import { App } from './App';
import './styles.css';

// Deterministic mode for screenshots (docs/testing.md, Determinism): motion off.
if (import.meta.env.VITE_DETERMINISTIC === '1') {
  document.documentElement.dataset.motion = 'off';
}

const root = document.getElementById('root');
if (root === null) throw new Error('#root missing in index.html');

createRoot(root).render(
  <StrictMode>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </StrictMode>,
);
