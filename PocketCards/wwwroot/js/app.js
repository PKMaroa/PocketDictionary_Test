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

window.pocketCards = {
    // 터치 화면에서는 키보드가 창을 가리므로 마우스를 쓸 때만 검색창(data-focus)에 바로 입력하게 합니다.
    showDialog: dialog => {
        if (!dialog || dialog.open) return;
        dialog.showModal();
        if (matchMedia('(hover: hover)').matches) dialog.querySelector('[data-focus]')?.focus();
    },
    closeDialog: dialog => dialog?.close(),
    scrollToTop: element => element?.scrollTo(0, 0),
    // 좁은 화면에서는 필터가 카드 위에 있어, 올리면 고르던 필터가 움직이므로 그대로 둡니다.
    showResultsTop: () => { if (matchMedia('(min-width: 901px)').matches) scrollTo(0, 0); },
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
    // 덱 일람 그림을 그려 blob: 주소와, 불러오지 못한 카드 그림 수를 돌려줍니다. sources는 카드마다 차례로 시도할 그림 주소입니다.
    deckImage: async (names, sources, energies, shapes, title, siteName) => {
        const cols = 5, cardW = 280, cardH = Math.round(cardW * 512 / 367), gap = 16, pad = 36, head = 104, foot = 64;
        const rows = Math.ceil(names.length / cols);
        const canvas = document.createElement('canvas');
        canvas.width = pad * 2 + cols * cardW + (cols - 1) * gap;
        canvas.height = head + rows * cardH + (rows - 1) * gap + foot;
        const g = canvas.getContext('2d');
        const font = (weight, size) => `${weight} ${size}px "Pretendard Variable", "Malgun Gothic", sans-serif`;
        const text = (value, x, y, color, align = 'left', width) => { g.fillStyle = color; g.textAlign = align; g.fillText(value, x, y, width); };
        const box = (x, y) => { g.beginPath(); g.roundRect(x, y, cardW, cardH, cardW * .045); };

        // 캔버스에 그린 뒤 파일로 뽑으려면 CORS로 받아야 합니다. 응답이 없으면 다음 주소로 넘어갑니다.
        const load = url => new Promise((resolve, reject) => {
            const image = new Image();
            const timer = setTimeout(() => { image.src = ''; reject(); }, 10000);
            image.crossOrigin = 'anonymous';
            image.referrerPolicy = 'no-referrer';
            image.onload = () => { clearTimeout(timer); resolve(image); };
            image.onerror = () => { clearTimeout(timer); reject(); };
            image.src = url;
        });
        const loadFirst = async urls => { for (const url of urls) try { return await load(url); } catch { } return null; };
        // 같은 카드 2장은 한 번만 받습니다.
        const loading = new Map();
        const images = await Promise.all(sources.map(urls => {
            if (!loading.has(urls[0])) loading.set(urls[0], loadFirst(urls));
            return loading.get(urls[0]);
        }));
        await document.fonts.load(font(700, 24), `${title} ${siteName}${names.join('')}`).catch(() => { });

        g.fillStyle = '#f5f6f8';
        g.fillRect(0, 0, canvas.width, canvas.height);
        g.textBaseline = 'middle';
        g.font = font(800, 40);
        text(title, pad, head / 2, '#15171c');

        // 덱 에너지는 오른쪽 위에 둡니다. 색은 화면과 같은 CSS 값을 씁니다.
        const probe = document.body.appendChild(document.createElement('span'));
        const size = 48;
        energies.forEach((energy, i) => {
            const x = canvas.width - pad - (energies.length - i) * (size + 12) + 12, y = (head - size) / 2;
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

        images.forEach((image, i) => {
            const x = pad + i % cols * (cardW + gap), y = head + Math.floor(i / cols) * (cardH + gap);
            g.save();
            box(x, y);
            if (image) {
                g.clip();
                g.drawImage(image, x, y, cardW, cardH);
            } else {
                g.fillStyle = '#e2e5ea';
                g.fill();
                g.font = font(700, 24);
                text(names[i], x + cardW / 2, y + cardH / 2, '#15171c', 'center', cardW - 24);
            }
            g.restore();
        });
        g.font = font(600, 22);
        text(siteName, canvas.width - pad, canvas.height - foot / 2, '#626873', 'right');

        const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
        if (!blob) throw new Error('PNG를 만들지 못했습니다.');
        return { url: URL.createObjectURL(blob), missing: images.filter(image => !image).length };
    },
    // 창이 열려 있는 동안 고르거나 붙여 넣은 이미지에서 QR을 읽어 component(DeckImportDialog)에 알립니다. 이미지는 밖으로 보내지 않습니다.
    watchQr: (dialog, component) => {
        // QR을 읽는 스크립트는 이 창을 쓸 때만 받습니다. 실패하면 다음 이미지에서 다시 받습니다.
        const script = path => new Promise((resolve, reject) => {
            const element = document.createElement('script');
            element.src = new URL(path, document.baseURI).href;
            element.onload = resolve;
            element.onerror = () => { element.remove(); reject(); };
            document.head.append(element);
        });
        const library = async () => {
            if (!window.jsQR) await script('lib/jsqr/jsQR.js');
            // 배포할 때 app.js 주소에 붙는 버전을 함께 써서 예전 파일이 남지 않게 합니다.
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
