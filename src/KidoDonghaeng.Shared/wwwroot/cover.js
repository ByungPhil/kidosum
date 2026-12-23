// 앱을 열 때 보이는 표지. Blazor가 준비되고 최소 시간이 지나면 걷힌다. 누르면 바로 걷힌다.
(function () {
    const MIN_MS = 2200;    // 표지를 읽을 수 있는 최소 시간
    const MAX_MS = 15000;   // 로딩이 실패해도 표지에 갇히지 않게

    // auto=true는 앱을 열 때(자동으로 걷힘), false는 메뉴에서 다시 볼 때(누를 때까지 유지)
    function show(auto) {
        if (document.querySelector('.cover')) return;
        const cover = document.createElement('div');
        cover.className = 'cover';
        cover.tabIndex = 0;
        cover.setAttribute('role', 'button');
        cover.setAttribute('aria-label', '기도숨, 하나님과 나누는 대화. 누르면 닫힙니다.');
        cover.innerHTML = `
<div class="cover-mark"><img src="_content/KidoDonghaeng.Shared/mark.svg" alt="" /></div>
<p class="cover-title">기도숨</p>
<p class="cover-sub">하나님과 나누는 대화</p>
<p class="cover-verse">“쉬지 말고 기도하라”<span>데살로니가전서 5:17</span></p>
<p class="cover-hint">${auto ? '화면을 누르면 시작합니다' : '화면을 누르면 닫힙니다'}</p>`;
        document.body.appendChild(cover);

        const started = Date.now();
        let closed = false;
        let timer = 0;
        function close() {
            if (closed) return;
            closed = true;
            clearInterval(timer);
            cover.classList.add('cover-out');
            setTimeout(() => cover.remove(), 450);
        }
        if (auto) {
            timer = setInterval(() => {
                const elapsed = Date.now() - started;
                const ready = document.querySelector('#app .app') && !document.querySelector('#app .boot');
                if ((ready && elapsed >= MIN_MS) || elapsed >= MAX_MS) close();
            }, 150);
        }

        cover.addEventListener('click', close);
        cover.addEventListener('keydown', e => {
            if (e.key === 'Enter' || e.key === ' ' || e.key === 'Escape') { e.preventDefault(); close(); }
        });
        if (!auto) cover.focus();
    }

    window.kidoCover = { show: () => show(false) };
    show(true);
})();
