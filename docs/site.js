const repo = 'ChristianDelMonte/RadioMaker_2';
const github = 'https://github.com/' + repo;
const get = selector => document.querySelector(selector);
const menu = get('#menu');
const nav = get('#nav');

function toggleMenu(open) {
  menu.setAttribute('aria-expanded', String(open));
  nav.classList.toggle('open', open);
}
menu.onclick = () => toggleMenu(!nav.classList.contains('open'));
document.addEventListener('click', event => {
  if (!menu.contains(event.target)) toggleMenu(false);
});
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && nav.classList.contains('open')) {
    toggleMenu(false);
    menu.focus();
  }
});

const shot = get('#screenShot');
const dialog = get('dialog');
const options = document.querySelectorAll('[data-image]');

function selectImage(button) {
  for (const item of options) item.setAttribute('aria-expanded', String(item === button));
  const image = shot.querySelector('img');
  image.src = 'assets/' + button.dataset.image + '.webp';
  image.alt = 'RadioMaker · ' + button.querySelector('b').textContent;
  shot.setAttribute('aria-label', get('#show').textContent + ' · ' + image.alt);
}
for (const item of options) item.onclick = () => selectImage(item);

function preview(image, title) {
  get('#caption').textContent = title;
  get('dialog img').src = image;
  dialog.showModal();
}
shot.onclick = () => preview(shot.querySelector('img').src, shot.querySelector('img').alt);
get('#show').onclick = () => preview('assets/interface.webp', 'RadioMaker');
dialog.addEventListener('click', event => {
  if (event.target === dialog) dialog.close();
});

const selector = get('#language');
const spanish = { page: document.title };
const labels = document.querySelectorAll('[data-i]');
for (const label of labels) spanish[label.dataset.i] = label.textContent;

function changeLanguage(code) {
  const strings = code === 'es' ? spanish : languages[code];
  selector.value = code;
  document.documentElement.lang = code === 'pt' ? 'pt-BR' : code;
  get('#code').textContent = code.toUpperCase();
  document.title = strings.page;
  get('meta[name="description"]').content = strings.intro;
  for (const label of labels) label.textContent = strings[label.dataset.i];
  selectImage(get('[data-image][aria-expanded="true"]'));
  for (const link of document.querySelectorAll('[data-guide]')) {
    link.href = github + '/blob/main/distribution/README-' + link.dataset.guide + (code === 'en' ? '.en.md' : '.md');
  }
  get('[data-i="licenses"]').href = github + (code === 'en'
    ? '/blob/main/README.en.md#-libraries-and-licenses'
    : '/blob/main/README.md#-librerías-y-licencias');
}

let preferred;
try { preferred = localStorage.getItem('rm-language'); } catch {}
const supported = ['es', 'en', 'pt'];
const requested = new URLSearchParams(location.search).get('lang');
const detected = navigator.language.slice(0, 2).toLowerCase();
changeLanguage([requested, preferred, detected, 'en'].find(code => supported.includes(code)));
selector.onchange = () => {
  const code = selector.value;
  changeLanguage(code);
  try { localStorage.setItem('rm-language', code); } catch {}
  if (requested && location.protocol !== 'file:') {
    const url = new URL(location.href);
    url.searchParams.set('lang', code);
    history.replaceState(null, '', url);
  }
};

// Releases/latest omits pre-releases. Switch all eight links together or
// keep the known working HTML links during uploads and API outages.
const packages = {
  win: /^RadioMaker-Setup-[\d.]+-win-x64\.exe$/i,
  winZip: /^RadioMaker-[\d.]+-windows-x64\.zip$/i,
  arm: /^RadioMaker-[\d.]+-mac-arm64\.dmg$/i,
  intel: /^RadioMaker-[\d.]+-mac-x64\.dmg$/i,
  armTar: /^RadioMaker-[\d.]+-mac-arm64\.tar\.gz$/i,
  intelTar: /^RadioMaker-[\d.]+-mac-x64\.tar\.gz$/i,
  linux: /^radiomaker_[\d.]+_amd64\.deb$/i,
  linuxTar: /^RadioMaker-[\d.]+-linux\.tar\.gz$/i
};

async function refreshDownloads() {
  const response = await fetch('https://api.github.com/repos/' + repo + '/releases?per_page=10');
  if (!response.ok) return;
  const releases = await response.json();
  for (const release of releases) {
    const tag = release.tag_name;
    if (release.draft || !/^v?\d[\w.+-]*$/i.test(tag)) continue;
    if (tag === get('#version').textContent) return;
    const files = {};
    for (const [key, pattern] of Object.entries(packages)) {
      const asset = release.assets.find(a => a.state === 'uploaded' && a.size > 0 && pattern.test(a.name));
      if (asset) files[key] = github + '/releases/download/' + tag + '/' + asset.name;
    }
    if (Object.keys(files).length !== Object.keys(packages).length) continue;
    for (const link of document.querySelectorAll('[data-file]')) link.href = files[link.dataset.file];
    get('#version').textContent = tag;
    get('#version').href = github + '/releases/tag/' + tag;
    return;
  }
}
if (location.protocol === 'https:') refreshDownloads().catch(() => {});
