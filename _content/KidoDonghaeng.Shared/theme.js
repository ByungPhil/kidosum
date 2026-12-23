// 테마 선택(a~l 12색 또는 system). 화면이 그려지기 전에 적용해 깜빡임을 막는다.
(function () {
    const key = 'kido.theme';
    const palettes = 'abcdefghijkl';   // a~f 다크, g~l 화이트
    const systemLight = window.matchMedia('(prefers-color-scheme: light)');
    let listener = null;

    function preference() {
        let value = null;
        try { value = localStorage.getItem(key); } catch { }
        if (value === 'system') return value;
        if (value === 'light') return 'g';   // 이전 버전의 저장값
        return value && value.length === 1 && palettes.includes(value) ? value : 'a';
    }

    function apply() {
        const chosen = preference();
        const palette = chosen === 'system' ? (systemLight.matches ? 'g' : 'a') : chosen;
        const theme = palette >= 'g' ? 'light' : 'dark';
        const root = document.documentElement;
        root.dataset.theme = theme;
        root.dataset.palette = palette;
        notify(chosen, theme);
    }

    function notify(chosen, theme) {
        if (!listener) return;
        // 상태 표시줄 색을 맞추도록 실제 배경색을 함께 보낸다. 스타일시트가 읽힌 뒤에만 값이 있다.
        const background = getComputedStyle(document.documentElement).getPropertyValue('--bg').trim();
        listener.invokeMethodAsync('OnThemeApplied', chosen, theme, background);
    }

    systemLight.addEventListener('change', apply);
    window.addEventListener('storage', e => { if (e.key === key) apply(); });
    apply();

    window.kidoTheme = {
        get: preference,
        set(value) {
            try { localStorage.setItem(key, value); } catch { return false; }
            apply();
            return true;
        },
        watch(dotnet) { listener = dotnet; apply(); }
    };
})();
