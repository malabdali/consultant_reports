// Add/edit title form: type-dependent sections, drag-and-drop upload and local preview before saving.
(function () {
    const form = document.getElementById('title-form');
    if (!form) return;

    const linkSection = document.getElementById('link-section');
    const fileSection = document.getElementById('file-section');
    const shareSection = document.getElementById('share-section');
    const dropzone = document.getElementById('dropzone');
    const dropLabel = document.getElementById('dropzone-label');
    const fileInput = fileSection.querySelector('input[type=file]');
    const previewWrap = document.getElementById('preview-wrap');
    const previewFrame = document.getElementById('preview-frame');
    const previewClose = document.getElementById('preview-close');
    const defaultLabel = dropLabel.textContent;
    let previewUrl = null;

    function syncType() {
        const isLink = form.querySelector('input[name=Type]:checked')?.value === 'Link';
        linkSection.classList.toggle('d-none', !isLink);
        fileSection.classList.toggle('d-none', isLink);
    }

    function syncVisibility() {
        const selected = form.querySelector('input[name=Visibility]:checked')?.value === 'SelectedUsers';
        shareSection.classList.toggle('d-none', !selected);
    }

    function clearPreview() {
        if (previewUrl) { URL.revokeObjectURL(previewUrl); previewUrl = null; }
        previewFrame.removeAttribute('src');
        previewWrap.classList.add('d-none');
    }

    function showPreview(file) {
        clearPreview();
        const name = file.name.toLowerCase();
        // MHTML is excluded: browsers don't render web archives from blob: URLs.
        if (!(name.endsWith('.html') || name.endsWith('.htm') || name.endsWith('.pdf'))) return;
        previewUrl = URL.createObjectURL(file);
        // PDFs cannot render inside a scripts-only sandbox; relax it for the local preview blob.
        if (name.endsWith('.pdf')) {
            previewFrame.removeAttribute('sandbox');
        } else {
            previewFrame.setAttribute('sandbox', 'allow-scripts');
        }
        previewFrame.src = previewUrl;
        previewWrap.classList.remove('d-none');
    }

    function setFile(file) {
        dropLabel.textContent = file ? file.name + ' (' + (file.size / 1048576).toFixed(2) + ' MB)' : defaultLabel;
        if (file) showPreview(file); else clearPreview();
    }

    dropzone.addEventListener('click', () => fileInput.click());
    dropzone.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); fileInput.click(); } });
    fileInput.addEventListener('change', () => setFile(fileInput.files[0] || null));

    ['dragover', 'dragenter'].forEach(ev =>
        dropzone.addEventListener(ev, e => { e.preventDefault(); dropzone.classList.add('dragover'); }));
    ['dragleave', 'drop'].forEach(ev =>
        dropzone.addEventListener(ev, e => { e.preventDefault(); dropzone.classList.remove('dragover'); }));
    dropzone.addEventListener('drop', e => {
        const file = e.dataTransfer.files[0];
        if (!file) return;
        const dt = new DataTransfer();
        dt.items.add(file);
        fileInput.files = dt.files;
        setFile(file);
    });

    previewClose.addEventListener('click', clearPreview);

    form.querySelectorAll('input[name=Type]').forEach(r => r.addEventListener('change', syncType));
    form.querySelectorAll('input[name=Visibility]').forEach(r => r.addEventListener('change', syncVisibility));
    syncType();
    syncVisibility();

    // Loading state on submit (uploads can take a while).
    form.addEventListener('submit', () => {
        document.getElementById('save-spinner').classList.remove('d-none');
        document.getElementById('save-btn').disabled = true;
        // Re-enable submit after navigation is cancelled (e.g. back button restore).
        setTimeout(() => { document.getElementById('save-btn').disabled = false; }, 30000);
    });
})();
