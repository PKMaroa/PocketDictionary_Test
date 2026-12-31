const version = new URL(document.currentScript.src).search;

// 사이트 프로그램이 준비되기 전이나 멈췄을 때 보이는 글(불러오는 중, 오류, 새로고침). 여기 말고는 모두 i18n 폴더의 번역을 씁니다.
const startTexts = {
    ko_KR: ['카드 정보를 불러오는 중입니다', '문제가 발생했습니다.', '새로고침'],
    en_US: ['Loading cards', 'Something went wrong.', 'Reload'],
    ja_JP: ['カード情報を読み込んでいます', '問題が発生しました。', '再読み込み'],
    zh_TW: ['正在載入卡牌資料', '發生錯誤。', '重新整理'],
    fr_FR: ['Chargement des cartes', 'Une erreur est survenue.', 'Recharger'],
    de_DE: ['Karten werden geladen', 'Ein Fehler ist aufgetreten.', 'Neu laden'],
    es_ES: ['Cargando cartas', 'Se ha producido un error.', 'Recargar'],
    it_IT: ['Caricamento delle carte', 'Si è verificato un errore.', 'Ricarica'],
    pt_BR: ['Carregando as cartas', 'Ocorreu um erro.', 'Recarregar'],
};

// 덱 그림(덱 일람, 2차원 코드)을 그리는 도구.
const cardHeight = width => Math.round(width * 512 / 367);
const fontOf = (weight, size) => `${weight} ${size}px "Pretendard Variable", "Malgun Gothic", sans-serif`;
// 캔버스에 그린 뒤 파일로 뽑으려면 CORS로 받아야 합니다. 10초 안에 응답이 없으면 실패로 봅니다.
const loadImage = url => new Promise((resolve, reject) => {
    const image = new Image();
    const timer = setTimeout(() => { image.src = ''; reject(new Error('시간 초과')); }, 10000);
    image.crossOrigin = 'anonymous';
    image.referrerPolicy = 'no-referrer';
    image.onload = () => { clearTimeout(timer); resolve(image); };
    image.onerror = () => { clearTimeout(timer); reject(new Error('그림을 받지 못했습니다.')); };
    image.src = url;
});
// sources는 카드마다 차례로 시도할 그림 주소입니다. 모두 실패한 카드는 null입니다. 그림에 쓸 글자의 글꼴도 함께 준비합니다.
const loadCards = async (sources, letters) => {
    const loadFirst = async urls => { for (const url of urls) try { return await loadImage(url); } catch { } return null; };
    // 같은 카드 2장은 한 번만 받습니다.
    const loading = new Map();
    for (const urls of sources) if (!loading.has(urls[0])) loading.set(urls[0], loadFirst(urls));
    const images = await Promise.all(sources.map(urls => loading.get(urls[0])));
    await document.fonts.load(fontOf(700, 24), letters).catch(() => { });
    return images;
};
const painter = (width, height, background) => {
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const g = canvas.getContext('2d');
    g.fillStyle = background;
    g.fillRect(0, 0, width, height);
    g.textBaseline = 'middle';
    const text = (value, x, y, weight, size, color, align = 'left', max) => {
        g.font = fontOf(weight, size);
        g.fillStyle = color;
        g.textAlign = align;
        g.fillText(value, x, y, max);
    };
    // 띄어쓰기에서 줄을 바꾸고, 한 단어가 한 줄보다 길면 글자 사이에서 바꿉니다.
    const wrap = (value, max) => {
        const lines = [];
        let line = '';
        for (const letter of value) {
            if (!line || g.measureText(line + letter).width <= max) { line += letter; continue; }
            const space = letter === ' ' ? line.length : line.lastIndexOf(' ');
            lines.push(space > 0 ? line.slice(0, space) : line);
            line = ((space > 0 ? line.slice(space + 1) : '') + letter).trimStart();
        }
        return [...lines, line];
    };
    return {
        height, text,
        image: (image, x, y) => g.drawImage(image, x, y),
        // 조금 줄여 한 줄에 들어가면 한 줄로, 아니면 maxLines줄에 들어가는 가장 큰 글자로 씁니다. 가장 작은 크기로도 넘치면 마지막 줄을 눌러 담습니다.
        fit: (value, max, sizes, maxLines) => {
            const tries = sizes.map(size => {
                g.font = fontOf(800, size);
                return { size, lines: wrap(value, max) };
            });
            const { size, lines: all } = tries.slice(0, -1).find(t => t.lines.length === 1) ?? tries.find(t => t.lines.length <= maxLines) ?? tries.at(-1);
            const lines = all.length > maxLines ? [...all.slice(0, maxLines - 1), all.slice(maxLines - 1).join(' ')] : all;
            return { lines, size, max, height: Math.round(lines.length * size * 1.25) };
        },
        lines: ({ lines, size, max }, x, y, align) => lines.forEach((line, i) => text(line, x, y + (i + .5) * size * 1.25, 800, size, '#15171c', align, max)),
        // 그림을 받지 못한 카드는 이름을 적은 회색 칸으로 둡니다.
        card: (image, name, x, y, w) => {
            const h = cardHeight(w);
            g.save();
            g.beginPath();
            g.roundRect(x, y, w, h, w * .045);
            if (image) {
                g.clip();
                g.drawImage(image, x, y, w, h);
            } else {
                g.fillStyle = '#e2e5ea';
                g.fill();
                text(name, x + w / 2, y + h / 2, 700, 24, '#15171c', 'center', w - 24);
            }
            g.restore();
        },
        // 에너지 색은 화면과 같은 CSS 값을 씁니다.
        energies: (energies, shapes, left, y, size) => {
            const probe = document.body.appendChild(document.createElement('span'));
            energies.forEach((energy, i) => {
                const x = left + i * (size + 12);
                probe.className = energy;
                g.fillStyle = getComputedStyle(probe).getPropertyValue('--element');
                g.beginPath();
                g.arc(x + size / 2, y + size / 2, size / 2, 0, Math.PI * 2);
                g.fill();
                g.save();
                g.translate(x + size * .17, y + size * .17);
                g.scale(size * .66 / 24, size * .66 / 24);
                g.fillStyle = '#fff';
                g.fill(new Path2D(shapes[i]), 'evenodd');
                g.restore();
            });
            probe.remove();
        },
        toUrl: async () => {
            const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
            if (!blob) throw new Error('PNG를 만들지 못했습니다.');
            return URL.createObjectURL(blob);
        },
    };
};

// 필요할 때만 받는 스크립트. 배포할 때 app.js 주소에 붙는 버전(version)을 함께 쓰면 예전 파일이 남지 않습니다.
const script = path => new Promise((resolve, reject) => {
    const element = document.createElement('script');
    element.src = new URL(path, document.baseURI).href;
    element.onload = resolve;
    element.onerror = () => { element.remove(); reject(); };
    document.head.append(element);
});

// 메가진화 연출을 그래픽 카드로 그릴 수 있는지. 처음 부를 때 mega.js를 받아 준비합니다.
const prepareMega = async () => {
    try {
        if (!window.megaEvolution) await script(`js/mega.js${version}`);
        return megaEvolution.prepare();
    } catch { return false; }
};

// 다이맥스 연출을 그래픽 카드로 그릴 수 있는지. 처음 부를 때 dynamax.js를 받아 준비합니다.
const prepareDynamax = async () => {
    try {
        if (!window.dynamax) await script(`js/dynamax.js${version}`);
        return dynamax.prepare();
    } catch { return false; }
};

// 테라스탈 연출을 그래픽 카드로 그릴 수 있는지. 처음 부를 때 tera.js를 받아 준비합니다.
const prepareTera = async () => {
    try {
        if (!window.terastal) await script(`js/tera.js${version}`);
        return terastal.prepare();
    } catch { return false; }
};

// 포켓몬 GX의 Z파워 연출을 그래픽 카드로 그릴 수 있는지. 처음 부를 때 zpower.js를 받아 준비합니다.
const prepareZ = async () => {
    try {
        if (!window.zpower) await script(`js/zpower.js${version}`);
        return zpower.prepare();
    } catch { return false; }
};

const scrollPage = window.scrollTo;

window.pocketCards = {
    // 메가 진화 버튼이 있는 상세 창을 열면 미리 준비해 두어, 눌렀을 때 바로 시작합니다.
    prepareMega: () => { if (!matchMedia('(prefers-reduced-motion: reduce)').matches) prepareMega(); },
    prepareDynamax: () => { if (!matchMedia('(prefers-reduced-motion: reduce)').matches) prepareDynamax(); },
    // 메가진화 연출을 시작하고 끝날 때까지 기다립니다. data-mega를 적기 전에는 CSS 애니메이션이 첫 장면에서 멈춰 있습니다.
    evolve: async art => {
        if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
        const drawn = await prepareMega();
        if (!art?.isConnected) return;
        art.dataset.mega = drawn ? 'gl' : 'css';
        const clock = art.querySelector('.mega').getAnimations()[0];
        if (drawn && clock) await megaEvolution.play(art, clock);
        else await clock?.finished.catch(() => { });
    },
    // 포켓몬 VMAX의 다이맥스 연출. 메가진화 연출과 같은 방식이고 js/dynamax.js가 그립니다.
    dynamax: async art => {
        if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
        const drawn = await prepareDynamax();
        if (!art?.isConnected) return;
        art.dataset.mega = drawn ? 'gl' : 'css';
        const clock = art.querySelector('.dmax').getAnimations()[0];
        if (drawn && clock) await dynamax.play(art, clock);
        else await clock?.finished.catch(() => { });
    },
    // 테라스탈 포켓몬의 테라스탈 연출. 메가진화 연출과 같은 방식이고 js/tera.js가 그립니다.
    terastal: async art => {
        if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
        const drawn = await prepareTera();
        if (!art?.isConnected) return;
        art.dataset.mega = drawn ? 'gl' : 'css';
        const clock = art.querySelector('.tera').getAnimations()[0];
        if (drawn && clock) await terastal.play(art, clock);
        else await clock?.finished.catch(() => { });
    },
    // 포켓몬 GX의 Z파워 연출. 메가진화 연출과 같은 방식이고 js/zpower.js가 그립니다.
    zpower: async art => {
        if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
        const drawn = await prepareZ();
        if (!art?.isConnected) return;
        art.dataset.mega = drawn ? 'gl' : 'css';
        const clock = art.querySelector('.gx').getAnimations()[0];
        if (drawn && clock) await zpower.play(art, clock);
        else await clock?.finished.catch(() => { });
    },
    // 메가진화하는 태그 팀 GX처럼 기믹이 둘인 카드는 연출을 이어 붙입니다.
    // 메가진화 연출(.mega)을 빛이 구체가 되어 터지는 데까지만 틀고, 그동안 멈춰 둔 Z파워 연출을 처음부터 틀어 카드가 나타납니다.
    megaZpower: async art => {
        if (matchMedia('(prefers-reduced-motion: reduce)').matches) return;
        const [megaDrawn, zDrawn] = await Promise.all([prepareMega(), prepareZ()]);
        if (!art?.isConnected) return;
        const drawn = megaDrawn && zDrawn, layer = art.querySelector('.mega');
        art.dataset.mega = drawn ? 'gl' : 'css';
        const rest = art.getAnimations({ subtree: true }).filter(a => !a.effect?.target?.closest('.mega'));
        rest.forEach(a => a.pause());
        // 구체가 터진 섬광 속(그래픽 1.6초, 간단한 연출 1.1초)에서 메가진화 연출을 끊어, 메가진화 문양이 나오기 전에 Z크리스탈로 넘어갑니다.
        const intro = layer.getAnimations()[0], cut = drawn ? 1600 : 1100;
        const megaDone = drawn && intro ? megaEvolution.play(art, intro) : Promise.resolve();
        await new Promise(resolve => {
            const tick = () => !art.isConnected || !intro || intro.playState !== 'running' || intro.currentTime >= cut ? resolve() : requestAnimationFrame(tick);
            tick();
        });
        intro?.finish();
        layer.hidden = true;
        await megaDone;
        if (!art.isConnected) return;
        rest.forEach(a => a.play());
        const clock = art.querySelector('.gx').getAnimations()[0];
        if (drawn && clock) await zpower.play(art, clock);
        else await clock?.finished.catch(() => { });
    },
    // 터치 화면에서는 키보드가 창을 가리므로 마우스를 쓸 때만 검색창(data-focus)에 바로 입력하게 합니다.
    showDialog: dialog => {
        if (!dialog || dialog.open) return;
        dialog.showModal();
        if (matchMedia('(hover: hover)').matches) dialog.querySelector('[data-focus]')?.focus();
    },
    closeDialog: dialog => dialog?.close(),
    scrollToTop: element => element?.scrollTo(0, 0),
    // Blazor는 주소가 바뀌면 다음에 그릴 때 scrollTo(0, 0)을 한 번 부릅니다. 같은 페이지에서 주소만 바꿀 때 그 한 번을 넘겨 보던 자리에 머뭅니다.
    keepScroll: () => { window.scrollTo = () => { window.scrollTo = scrollPage; }; },
    // 좁은 화면에서는 필터가 카드 위에 있어, 올리면 고르던 필터가 움직이므로 그대로 둡니다.
    showResultsTop: () => { if (matchMedia('(min-width: 901px)').matches) scrollPage.call(window, 0, 0); },
    // 저장소를 막아 둔 브라우저에서도 사이트는 동작해야 합니다.
    load: key => { try { return localStorage.getItem(key); } catch { return null; } },
    save: (key, value) => { try { localStorage.setItem(key, value); } catch { } },
    // 글꼴과 줄바꿈, 화면 읽기 프로그램이 언어에 맞게 동작하도록 문서의 언어를 적고, 오류 막대의 글을 바꿉니다.
    setLanguage: code => {
        document.documentElement.lang = ['zh_TW', 'pt_BR'].includes(code) ? code.replace('_', '-') : code.slice(0, 2);
        const [, error, reload] = startTexts[code], bar = document.getElementById('blazor-error-ui');
        bar.firstChild.textContent = `${error} `;
        bar.querySelector('.reload').textContent = reload;
    },
    confirm: message => window.confirm(message),
    // 덱 일람 그림. covers는 대표 카드가 names에서 몇 번째인지입니다. 대표 카드가 있으면 위쪽 왼쪽에 제목과 덱 에너지, 오른쪽에 대표 카드를 크게 둡니다.
    deckImage: async (names, sources, covers, energies, shapes, title, siteName) => {
        const images = await loadCards(sources, title + siteName + names.join(''));
        const cols = 5, cardW = 280, cardH = cardHeight(cardW), gap = 16, pad = 36, foot = 64, coverW = 230, icon = covers.length ? 56 : 48;
        const head = covers.length ? pad * 2 + cardHeight(coverW) : 104;
        const width = pad * 2 + cols * cardW + (cols - 1) * gap;
        const rows = Math.ceil(names.length / cols);
        const p = painter(width, head + rows * cardH + (rows - 1) * gap + foot, '#f5f6f8');

        const coversW = covers.length * (coverW + gap), energiesW = energies.length * (icon + 12) - 12;
        covers.forEach((n, i) => p.card(images[n], names[n], width - pad - coversW + gap + i * (coverW + gap), pad, coverW));
        if (covers.length) {
            const lines = p.fit(title, width - pad * 2 - coversW - 24, [60, 52, 44, 36], 2);
            const top = (head - lines.height - 24 - icon) / 2;
            p.lines(lines, pad, top);
            p.energies(energies, shapes, pad, top + lines.height + 24, icon);
        } else {
            const lines = p.fit(title, width - pad * 2 - energiesW - 24, [40, 34], 1);
            p.lines(lines, pad, (head - lines.height) / 2);
            p.energies(energies, shapes, width - pad - energiesW, (head - icon) / 2, icon);
        }
        images.forEach((image, i) => p.card(image, names[i], pad + i % cols * (cardW + gap), head + Math.floor(i / cols) * (cardH + gap), cardW));
        p.text(siteName, width - pad, p.height - foot / 2, 600, 22, '#626873', 'right');
        return { url: await p.toUrl(), missing: images.filter(image => !image).length };
    },
    // 2차원 코드 그림. 위에서부터 제목, 대표 카드, 코드를 가운데에 놓습니다. 게임이 읽을 수 있게 코드는 만든 크기 그대로 흰 바탕에 그립니다.
    qrImage: async (qr, names, sources, title, siteName) => {
        const [code, images] = await Promise.all([loadImage(qr), loadCards(sources, title + siteName + names.join(''))]);
        const width = 720, pad = 40, gap = 16, coverW = 200, foot = 56;
        const measure = painter(1, 1, '#fff').fit(title, width - pad * 2, [48, 42, 36], 2);
        const titleH = title ? measure.height + 20 : 0, coversH = names.length ? cardHeight(coverW) + 8 : 0;
        const p = painter(width, pad + titleH + coversH + code.naturalHeight + foot, '#fff');
        if (title) p.lines(measure, width / 2, pad, 'center');
        const left = (width - names.length * (coverW + gap) + gap) / 2;
        images.forEach((image, i) => p.card(image, names[i], left + i * (coverW + gap), pad + titleH, coverW));
        p.image(code, (width - code.naturalWidth) / 2, pad + titleH + coversH);
        p.text(siteName, width / 2, p.height - foot / 2, 600, 20, '#626873', 'center');
        return { url: await p.toUrl(), missing: images.filter(image => !image).length };
    },
    // 창이 열려 있는 동안 고르거나 붙여 넣은 이미지에서 QR을 읽어 component(DeckImportDialog)에 알립니다. 이미지는 밖으로 보내지 않습니다.
    watchQr: (dialog, component) => {
        // QR을 읽는 스크립트는 이 창을 쓸 때만 받습니다. 실패하면 다음 이미지에서 다시 받습니다.
        const library = async () => {
            if (!window.jsQR) await script('lib/jsqr/jsQR.js');
            if (!window.readDeckQr) await script(`js/deck-qr.js${version}`);
        };
        const open = file => new Promise((resolve, reject) => {
            const image = new Image(), url = URL.createObjectURL(file);
            image.onload = () => { URL.revokeObjectURL(url); resolve(image); };
            image.onerror = () => { URL.revokeObjectURL(url); reject(); };
            image.src = url;
        });
        const read = async file => {
            let image;
            try { image = await open(file); } catch { return ['image', null]; }
            if (!image.naturalWidth || !image.naturalHeight) return ['image', null];
            try { await library(); } catch { return ['failed', null]; }
            const text = readDeckQr(image);
            return text ? ['ok', text] : ['none', null];
        };
        let latest = 0;
        const start = async file => {
            const turn = ++latest;
            await component.invokeMethodAsync('OnQrReading');
            // "찾는 중"이 먼저 보이도록 화면을 한 번 그린 뒤에 읽습니다.
            await new Promise(resolve => setTimeout(resolve, 50));
            const result = await read(file);
            // 그사이 다른 이미지를 골랐거나 창을 닫았으면 버립니다.
            if (turn === latest && dialog.isConnected && dialog.open) await component.invokeMethodAsync('OnQrRead', ...result);
        };
        dialog.querySelector('input[type=file]').addEventListener('change', e => {
            const [file] = e.target.files;
            if (file) start(file);
            e.target.value = '';
        });
        const paste = e => {
            if (!dialog.isConnected) return document.removeEventListener('paste', paste);
            const file = [...e.clipboardData?.files ?? []].find(f => f.type.startsWith('image/'));
            if (file && dialog.open) { e.preventDefault(); start(file); }
        };
        document.addEventListener('paste', paste);
        dialog.addEventListener('close', () => document.removeEventListener('paste', paste));
    },
    // data:나 blob: 주소의 PNG를 클립보드에 이미지로 넣습니다. Safari는 클릭 직후에 write를 불러야 하므로 Blob은 Promise로 넘깁니다.
    copyImage: async dataUrl => {
        try {
            if (!navigator.clipboard?.write || typeof ClipboardItem === 'undefined') return false;
            const blob = fetch(dataUrl).then(r => r.blob());
            await navigator.clipboard.write([new ClipboardItem({ 'image/png': blob })]);
            return true;
        } catch { return false; }
    }
};

// 첫 화면부터 지난번에 고른 언어로 보여 줍니다.
(() => {
    const code = pocketCards.load('card-language');
    if (!startTexts[code]) return;
    pocketCards.setLanguage(code);
    document.querySelector('#app p').textContent = startTexts[code][0];
})();

// 체크박스 목록을 콤보박스 버튼 바로 아래에, 자리가 모자라면 위에 맞춥니다.
(() => {
    const wantedHeight = 640, minWidth = 340, gap = 6, edge = 16;
    let open = null, up = false;
    const buttonOf = list => document.querySelector(`[popovertarget="${list.id}"]`);
    // 목록은 뷰포트가 허락하는 만큼 넉넉하게 폅니다. 고르는 동안 뒤집히지 않도록 방향은 열 때와 창 크기가 바뀔 때만 정합니다.
    const chooseSide = () => {
        const box = open && buttonOf(open)?.getBoundingClientRect();
        if (!box) return;
        // 열기 전에는 높이를 잴 수 없어 줄 수로 어림합니다. 트리는 펼치면 길어지므로 최대로 봅니다.
        const wanted = open.querySelector('.tree-row') ? wantedHeight
            : Math.min(wantedHeight, open.querySelectorAll('label, .combo-group').length * 42 + 70);
        const below = innerHeight - box.bottom, above = box.top;
        up = below < wanted + gap + edge && above > below;
    };
    const place = () => {
        const box = open && buttonOf(open)?.getBoundingClientRect();
        if (!box) return;
        const width = Math.min(Math.max(box.width, minWidth), document.documentElement.clientWidth - edge * 2);
        open.style.width = `${width}px`;
        open.style.left = `${Math.max(edge, Math.min(box.left, document.documentElement.clientWidth - edge - width))}px`;
        open.style.maxHeight = `${Math.min((up ? box.top : innerHeight - box.bottom) - gap - edge, wantedHeight)}px`;
        open.style.top = up ? 'auto' : `${box.bottom + gap}px`;
        open.style.bottom = up ? `${innerHeight - box.top + gap}px` : 'auto';
    };
    // toggle 이벤트는 위로 전달되지 않아 캡처 단계에서 받습니다.
    document.addEventListener('beforetoggle', e => {
        if (!e.target.classList?.contains('combo-list')) return;
        open = e.newState === 'open' ? e.target : open === e.target ? null : open;
        chooseSide();
        place();
    }, true);
    addEventListener('scroll', place, true);
    addEventListener('resize', () => { chooseSide(); place(); });
    // 고른 항목이 맨 위로 옮겨지면 초점을 잃으므로 옮겨 간 자리에 다시 둡니다. Blazor가 목록을 다시 그리기 전에 받도록 캡처 단계를 씁니다.
    document.addEventListener('change', e => {
        const list = e.target.closest?.('.combo-list');
        if (!list || e.target.type !== 'checkbox') return;
        const { value } = e.target;
        const observer = new MutationObserver(() => {
            observer.disconnect();
            if (document.activeElement === document.body) list.querySelector(`input[value="${CSS.escape(value)}"]`)?.focus({ preventScroll: true });
        });
        observer.observe(list, { childList: true, subtree: true });
    }, true);
})();

// 상단 바의 게임 메뉴(카드 사전 / 덱 빌드)를 그 게임 버튼 바로 아래에 펼치고, 메뉴를 고르면 닫습니다.
(() => {
    const gap = 6, edge = 8;
    document.addEventListener('toggle', e => {
        const menu = e.target;
        if (!menu.classList?.contains('nav-menu') || e.newState !== 'open') return;
        const box = document.querySelector(`[popovertarget="${menu.id}"]`)?.getBoundingClientRect();
        if (!box) return;
        menu.style.minWidth = `${box.width}px`;
        menu.style.top = `${box.bottom + gap}px`;
        menu.style.left = `${Math.max(edge, Math.min(box.left, document.documentElement.clientWidth - edge - menu.offsetWidth))}px`;
    }, true);
    document.addEventListener('click', e => {
        const menu = e.target.closest?.('.nav-menu');
        if (menu && e.target.closest('a')) menu.hidePopover();
    });
    // 화면을 굴리면 버튼과 어긋나므로 닫습니다.
    addEventListener('scroll', () => document.querySelectorAll('.nav-menu:popover-open').forEach(m => m.hidePopover()), { passive: true });
})();

// 빛 효과가 있는 카드는 마우스가 있는 쪽으로 기웁니다. 카드 안에서의 위치(0~1)만 넣고, 모양은 app.css의 .fx가 정합니다.
(() => {
    const still = matchMedia('(prefers-reduced-motion: reduce)');
    const inside = v => Math.min(1, Math.max(0, v)).toFixed(3);
    let last = null;
    document.addEventListener('pointermove', e => {
        const tile = e.pointerType === 'touch' || still.matches ? null : e.target.closest?.('.tile, .card-large');
        const art = tile?.querySelector('.fx') ?? null;
        if (last && last !== art) { last.style.removeProperty('--mx'); last.style.removeProperty('--my'); }
        last = art;
        if (!art) return;
        const box = tile.getBoundingClientRect(); // 기울어진 그림이 아니라 움직이지 않는 바깥 틀을 기준으로 잽니다.
        art.style.setProperty('--mx', inside((e.clientX - box.left) / art.offsetWidth));
        art.style.setProperty('--my', inside((e.clientY - box.top) / art.offsetHeight));
    }, { passive: true });
})();

// 숫자만 적는 칸(data-digits)에 부호, 소수점, 글자가 들어가지 않게 합니다.
document.addEventListener('beforeinput', e => {
    if (e.target.matches?.('[data-digits]') && /\D/.test(e.data ?? '')) e.preventDefault();
});
