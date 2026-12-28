// Full screen toggle for the viewer area.
(function () {
    const btn = document.getElementById('btn-fullscreen');
    const area = document.getElementById('viewer-area');
    if (!btn || !area) return;
    btn.addEventListener('click', function () {
        if (document.fullscreenElement) {
            document.exitFullscreen();
        } else {
            area.requestFullscreen().catch(function () { /* unsupported */ });
        }
    });
})();
