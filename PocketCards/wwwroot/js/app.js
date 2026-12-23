window.pocketCards = {
    showDialog: dialog => { if (dialog && !dialog.open) dialog.showModal(); },
    closeDialog: dialog => dialog?.close(),
    // 좁은 화면에서는 필터가 카드 위에 있어, 올리면 고르던 필터가 움직이므로 그대로 둡니다.
    showResultsTop: () => { if (matchMedia('(min-width: 901px)').matches) scrollTo(0, 0); },
    // 저장소를 막아 둔 브라우저에서도 사이트는 동작해야 합니다.
    load: key => { try { return localStorage.getItem(key); } catch { return null; } },
    save: (key, value) => { try { localStorage.setItem(key, value); } catch { } }
};

// 체크박스 목록을 콤보박스 버튼 바로 아래에, 자리가 모자라면 위에 맞춥니다.
(() => {
    let open = null;
    const place = () => {
        if (!open) return;
        const button = document.querySelector(`[popovertarget="${open.id}"]`);
        if (!button) return;
        const box = button.getBoundingClientRect();
        const below = innerHeight - box.bottom - 16, above = box.top - 16;
        const up = below < 240 && above > below;
        open.style.left = `${box.left}px`;
        open.style.width = `${box.width}px`;
        open.style.maxHeight = `${Math.min(up ? above : below, 420)}px`;
        open.style.top = up ? 'auto' : `${box.bottom + 6}px`;
        open.style.bottom = up ? `${innerHeight - box.top + 6}px` : 'auto';
    };
    // toggle 이벤트는 위로 전달되지 않아 캡처 단계에서 받습니다.
    document.addEventListener('beforetoggle', e => {
        if (!e.target.classList?.contains('combo-list')) return;
        open = e.newState === 'open' ? e.target : open === e.target ? null : open;
        place();
    }, true);
    // 터치 화면에서는 키보드가 목록을 가리므로 마우스를 쓸 때만 검색창에 바로 입력하게 합니다.
    document.addEventListener('toggle', e => {
        if (e.newState === 'open' && matchMedia('(hover: hover)').matches) e.target.querySelector?.('.combo-search input')?.focus();
    }, true);
    addEventListener('scroll', place, true);
    addEventListener('resize', place);
})();
