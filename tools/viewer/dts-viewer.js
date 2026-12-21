// DTS file viewer: draws Gerber and drill files (one layer, or a whole board from a zip) with tracespace,
// and gives pictures and drawings wheel-zoom and drag-pan. Bundled into wwwroot/js/dts-viewer.js.
import { read, plot, renderLayers, renderBoard, stringifySvg } from '@tracespace/core';
import { unzipSync } from 'fflate';

const GERBER_EXT = /\.(gbr|ger|pho|art|gtl|gbl|gto|gbo|gts|gbs|gtp|gbp|gko|gm\d*|gml|gpt|gpb|g\d+|gp\d+|drl|xln|exc|txt|ncd|nc|drd|cmp|sol|stc|sts|plc|pls|crc|crs|oln|fab|out|bor)$/i;

async function filesFrom(url, name) {
  const res = await fetch(url, { credentials: 'same-origin' });
  if (!res.ok) throw new Error(`Couldn't load ${name} (${res.status})`);
  const buf = new Uint8Array(await res.arrayBuffer());
  if (/\.zip$/i.test(name)) {
    const entries = unzipSync(buf);
    return Object.entries(entries)
      .filter(([n, d]) => d.length > 0 && !n.endsWith('/') && !/(^|\/)(__MACOSX|\.)/.test(n) && GERBER_EXT.test(n))
      .map(([n, d]) => new File([d], n.split('/').pop()));
  }
  return [new File([buf], name)];
}

// Pan and zoom one element inside its frame: wheel zooms at the pointer, drag pans, double-click fits.
function panZoom(frame, inner) {
  let s = 1, x = 0, y = 0, drag = null;
  const apply = () => { inner.style.transform = `translate(${x}px, ${y}px) scale(${s})`; };
  const fit = () => { s = 1; x = 0; y = 0; apply(); };
  frame.onwheel = e => {
    e.preventDefault();
    const r = frame.getBoundingClientRect(), px = e.clientX - r.left, py = e.clientY - r.top;
    const k = Math.exp(-e.deltaY * 0.0015), ns = Math.min(40, Math.max(0.2, s * k));
    x = px - (px - x) * (ns / s); y = py - (py - y) * (ns / s); s = ns; apply();
  };
  frame.onpointerdown = e => { drag = { sx: e.clientX - x, sy: e.clientY - y }; frame.setPointerCapture(e.pointerId); frame.classList.add('dragging'); };
  frame.onpointermove = e => { if (drag) { x = e.clientX - drag.sx; y = e.clientY - drag.sy; apply(); } };
  frame.onpointerup = frame.onpointercancel = () => { drag = null; frame.classList.remove('dragging'); };
  frame.ondblclick = fit;
  frame._dtsZoom = { fit, by: f => { const r = frame.getBoundingClientRect(); frame.onwheel({ preventDefault() {}, clientX: r.left + r.width / 2, clientY: r.top + r.height / 2, deltaY: -Math.log(f) / 0.0015 }); } };
  fit();
}

function show(frame, svgText) {
  frame.innerHTML = '';
  const inner = document.createElement('div');
  inner.className = 'dv-inner';
  inner.innerHTML = svgText;
  const svg = inner.querySelector('svg');
  if (svg) { svg.removeAttribute('width'); svg.removeAttribute('height'); svg.setAttribute('preserveAspectRatio', 'xMidYMid meet'); }
  frame.appendChild(inner);
  panZoom(frame, inner);
}

function loadScript(src) {
  return new Promise((ok, fail) => {
    const s = document.createElement('script');
    s.src = src; s.onload = ok; s.onerror = () => fail(new Error('Couldn\'t load the 3D viewer.'));
    document.head.appendChild(s);
  });
}

window.dtsViewer = {
  /** Shows an STL, 3MF or OBJ in 3D (loads the 3D viewer the first time). */
  async model(frame, url, name) {
    if (!window.dts3d) {
      frame.innerHTML = '<div class="dv-msg">Loading the 3D viewer…</div>';
      try { await loadScript('/js/dts-3d.js'); }
      catch (e) { frame.innerHTML = `<div class="dv-msg err">${e.message}</div>`; return null; }
    }
    return window.dts3d.show(frame, url, name);
  },
  model3dFit(frame) { window.dts3d?.fit(frame); },
  model3dZoom(frame, f) { window.dts3d?.zoom(frame, f); },
  model3dDispose(frame) { window.dts3d?.dispose(frame); },
  /** Draws a Gerber, drill file or zip of them. mode: 'top' | 'bottom' | 'layers'. Returns the layers found. */
  async gerber(frame, url, name, mode) {
    frame.innerHTML = '<div class="dv-msg">Drawing…</div>';
    try {
      const files = await filesFrom(url, name);
      if (files.length === 0) throw new Error('No Gerber or drill files found in it.');
      const plotted = plot(await read(files));
      const layers = renderLayers(plotted);
      const known = plotted.layers.filter(l => l.type);
      if (mode !== 'layers' && files.length > 1 && known.some(l => l.type === 'copper')) {
        const board = renderBoard(layers);
        show(frame, stringifySvg(mode === 'bottom' ? board.bottom : board.top));
      } else {
        // One layer, or a set with no copper: draw each layer stacked in its own colour.
        const colors = ['#c87533', '#2e7d32', '#1565c0', '#6a1b9a', '#ad1457', '#00838f', '#5d4037', '#455a64'];
        const parts = plotted.layers.map((l, i) => {
          const svg = stringifySvg(layers.rendersById[l.id]);
          return svg.replace('<svg', `<svg style="color:${colors[i % colors.length]}"`);
        });
        // Frame every layer with a margin, so pads at the edge aren't cut off.
        const boxes = plotted.layers.map(l => layers.rendersById[l.id]?.properties?.viewBox).filter(Boolean)
          .map(v => String(v).split(/[\s,]+/).map(Number)).filter(v => v.length === 4 && v.every(isFinite) && v[2] > 0 && v[3] > 0);
        let vbText = '0 0 100 100';
        if (boxes.length) {
          const x0 = Math.min(...boxes.map(v => v[0])), y0 = Math.min(...boxes.map(v => v[1]));
          const x1 = Math.max(...boxes.map(v => v[0] + v[2])), y1 = Math.max(...boxes.map(v => v[1] + v[3]));
          const m = Math.max(x1 - x0, y1 - y0) * 0.04;
          vbText = `${x0 - m} ${y0 - m} ${x1 - x0 + 2 * m} ${y1 - y0 + 2 * m}`;
        }
        const inner = parts.map(p => p.replace(/^<svg[^>]*>/, m => `<g style="${(m.match(/style="([^"]*)"/) || [, ''])[1]}">`).replace(/<\/svg>\s*$/, '</g>'));
        show(frame, `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${vbText}" fill="currentColor" stroke="currentColor">${inner.join('')}</svg>`);
      }
      return plotted.layers.map(l => `${l.filename}: ${l.type ?? 'unknown'}${l.side ? ' ' + l.side : ''}`);
    } catch (e) {
      frame.innerHTML = `<div class="dv-msg err">${(e && e.message ? e.message : String(e)).replace(/</g, '&lt;')}</div>`;
      return [];
    }
  },
  /** Pan and zoom for an image or an SVG drawing already in the frame. */
  zoomable(frame) {
    const inner = frame.querySelector('.dv-inner');
    if (inner) panZoom(frame, inner);
  },
  zoom(frame, f) { frame && frame._dtsZoom && frame._dtsZoom.by(f); },
  /** Scrolls the page so the whole viewer is on screen, if it isn't. */
  reveal(el) {
    if (!el) return;
    const r = el.getBoundingClientRect();
    if (r.top < 70 || r.top > 140) window.scrollBy({ top: r.top - 78, behavior: 'smooth' });
  },
  fit(frame) { frame && frame._dtsZoom && frame._dtsZoom.fit(); },
};
