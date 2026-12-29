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

const scrollPage = window.scrollTo;

window.pocketCards = {
    // 메가 진화 버튼이 있는 상세 창을 열면 미리 준비해 두어, 눌렀을 때 바로 시작합니다.
    prepareMega: () => { if (!matchMedia('(prefers-reduced-motion: reduce)').matches) prepareMega(); },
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
    // 덱으로 만드는 그림. kind는 list(덱 일람)나 code(2차원 코드)입니다.
    deckImage: async (kind, ...deck) => {
        if (!window.deckImages) await script(`js/deck-image.js${version}`);
        return deckImages[kind](...deck);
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
