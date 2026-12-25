window.pocketCards = {
    showDialog: dialog => { if (dialog && !dialog.open) dialog.showModal(); },
    closeDialog: dialog => dialog?.close(),
    scrollToTop: element => element?.scrollTo(0, 0),
    // 좁은 화면에서는 필터가 카드 위에 있어, 올리면 고르던 필터가 움직이므로 그대로 둡니다.
    showResultsTop: () => { if (matchMedia('(min-width: 901px)').matches) scrollTo(0, 0); },
    // 저장소를 막아 둔 브라우저에서도 사이트는 동작해야 합니다.
    load: key => { try { return localStorage.getItem(key); } catch { return null; } },
    save: (key, value) => { try { localStorage.setItem(key, value); } catch { } },
    confirm: message => window.confirm(message),
    // data: 주소의 PNG를 클립보드에 이미지로 넣습니다. Safari는 클릭 직후에 write를 불러야 하므로 Blob은 Promise로 넘깁니다.
    copyImage: async dataUrl => {
        try {
            if (!navigator.clipboard?.write || typeof ClipboardItem === 'undefined') return false;
            const blob = fetch(dataUrl).then(r => r.blob());
            await navigator.clipboard.write([new ClipboardItem({ 'image/png': blob })]);
            return true;
        } catch { return false; }
    }
};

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
    // 터치 화면에서는 키보드가 목록을 가리므로 마우스를 쓸 때만 검색창에 바로 입력하게 합니다.
    document.addEventListener('toggle', e => {
        if (e.newState === 'open' && matchMedia('(hover: hover)').matches) e.target.querySelector?.('.combo-search input')?.focus();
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
