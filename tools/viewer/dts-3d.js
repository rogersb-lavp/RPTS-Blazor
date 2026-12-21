// DTS 3D model viewer: STL, 3MF and OBJ files shown on a build plate, with orbit, zoom and pan.
// Bundled into wwwroot/js/dts-3d.js and loaded only when a 3D file is opened.
import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { STLLoader } from 'three/examples/jsm/loaders/STLLoader.js';
import { OBJLoader } from 'three/examples/jsm/loaders/OBJLoader.js';
import { ThreeMFLoader } from 'three/examples/jsm/loaders/3MFLoader.js';

function dispose(el) {
  const v = el._dts3d;
  if (!v) return;
  cancelAnimationFrame(v.raf);
  v.ro.disconnect();
  v.controls.dispose();
  v.renderer.dispose();
  v.scene.traverse(o => { o.geometry?.dispose?.(); (Array.isArray(o.material) ? o.material : [o.material]).forEach(m => m?.dispose?.()); });
  el._dts3d = null;
}

async function load(url, name) {
  const res = await fetch(url, { credentials: 'same-origin' });
  if (!res.ok) throw new Error(`Couldn't load ${name} (${res.status})`);
  const buf = await res.arrayBuffer();
  const ext = name.toLowerCase().split('.').pop();
  const material = new THREE.MeshStandardMaterial({ color: 0xf28c28, roughness: 0.55, metalness: 0.05 });
  if (ext === 'stl') {
    const g = new STLLoader().parse(buf);
    g.computeVertexNormals();
    return new THREE.Mesh(g, g.hasColors ? new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.55 }) : material);
  }
  if (ext === 'obj') {
    const obj = new OBJLoader().parse(new TextDecoder().decode(buf));
    obj.traverse(o => { if (o.isMesh && (!o.material || o.material.type === 'MeshPhongMaterial')) o.material = material; });
    return obj;
  }
  if (ext === '3mf') return new ThreeMFLoader().parse(buf);
  throw new Error(`.${ext} files can't be shown in 3D here.`);
}

window.dts3d = {
  /** Shows the model in el. Returns its size in model units (mm for print files) and triangle count. */
  async show(el, url, name) {
    dispose(el);
    el.innerHTML = '<div class="dv-msg">Loading model…</div>';
    let obj;
    try { obj = await load(url, name); }
    catch (e) { el.innerHTML = `<div class="dv-msg err">${String(e.message || e).replace(/</g, '&lt;')}</div>`; return null; }
    el.innerHTML = '';

    // Print files are Z-up; three.js is Y-up.
    const holder = new THREE.Group();
    holder.add(obj);
    holder.rotation.x = -Math.PI / 2;
    holder.updateMatrixWorld(true);
    const box = new THREE.Box3().setFromObject(holder);
    const size = box.getSize(new THREE.Vector3());
    const center = box.getCenter(new THREE.Vector3());
    holder.position.set(-center.x, -box.min.y, -center.z);   // sit it on the plate, centred

    let tris = 0;
    obj.traverse(o => { if (o.isMesh) { const g = o.geometry; tris += g.index ? g.index.count / 3 : g.attributes.position.count / 3; } });

    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0xeef1f5);
    scene.add(holder);
    scene.add(new THREE.HemisphereLight(0xffffff, 0x8a94a6, 1.1));
    const sun = new THREE.DirectionalLight(0xffffff, 1.6);
    sun.position.set(1, 2, 1.5);
    scene.add(sun);
    const back = new THREE.DirectionalLight(0xffffff, 0.5);
    back.position.set(-1.5, 1, -1);
    scene.add(back);

    const span = Math.max(size.x, size.z, 10);
    const plate = Math.ceil(span * 1.6 / 10) * 10;
    const grid = new THREE.GridHelper(plate, Math.max(4, plate / 10), 0x9aa4b2, 0xc9d0da);
    scene.add(grid);

    const w = el.clientWidth || 600, h = el.clientHeight || 400;
    const camera = new THREE.PerspectiveCamera(35, w / h, 0.1, plate * 50);
    const r = Math.max(size.x, size.y, size.z, 10);
    const home = () => {
      camera.position.set(r * 1.6, r * 1.3, r * 1.9);
      controls.target.set(0, size.y / 2, 0);
      controls.update();
    };
    const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    renderer.setSize(w, h);
    el.appendChild(renderer.domElement);
    const controls = new OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    home();

    const ro = new ResizeObserver(() => {
      const W = el.clientWidth, H = el.clientHeight;
      if (!W || !H) return;
      camera.aspect = W / H; camera.updateProjectionMatrix(); renderer.setSize(W, H);
    });
    ro.observe(el);
    const v = { renderer, controls, scene, ro, raf: 0, home, camera };
    const tick = () => { v.raf = requestAnimationFrame(tick); controls.update(); renderer.render(scene, camera); };
    tick();
    el._dts3d = v;
    el.ondblclick = home;
    return { x: +size.x.toFixed(2), y: +size.z.toFixed(2), z: +size.y.toFixed(2), triangles: Math.round(tris) };
  },
  fit(el) { el?._dts3d?.home(); },
  zoom(el, f) {
    const v = el?._dts3d; if (!v) return;
    const t = v.controls.target, p = v.camera.position;
    p.sub(t).multiplyScalar(1 / f).add(t); v.controls.update();
  },
  dispose,
};
