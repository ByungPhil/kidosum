const dialogs = new Map();

// 시트를 열면 배경을 비활성화하고 초점을 옮긴다. 닫으면 되돌린다.
export function openDialog(id, overlay) {
    const previous = document.activeElement;
    const others = [...overlay.parentElement.children].filter(e => e !== overlay && !e.inert);
    others.forEach(e => e.inert = true);
    dialogs.set(id, { previous, others });
    (overlay.querySelector('[data-autofocus]') ?? overlay.querySelector('button, input, textarea, select'))?.focus();
}

export function closeDialog(id) {
    const state = dialogs.get(id);
    if (!state) return;
    dialogs.delete(id);
    state.others.forEach(e => e.inert = false);
    // 화면이 갱신되어 사라질 요소가 걷힌 뒤에 초점을 옮긴다.
    setTimeout(() => {
        const target = state.previous?.isConnected && state.previous !== document.body
            ? state.previous
            : document.querySelector('.app-body button, .app-body a, .app-header a, .app-header button');
        target?.focus();
    }, 50);
}

export function watch(dotnet) {
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible') dotnet.invokeMethodAsync('OnVisible');
    });
    window.addEventListener('storage', e => {
        if (e.key === 'kido.data') dotnet.invokeMethodAsync('OnStorageChanged');
    });
}
