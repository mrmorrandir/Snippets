(() => {
    'use strict';

    const streamUrl = `${window.APP_BASE ?? ''}/api/deviations/stream`;

    // Mapping of all measurable deviation types.
    // actual/limit are functions applied to the raw SSE record (camelCase JSON).
    // test covers both the normal- and highly-exceeded variants, which are mutually exclusive
    // in the monitoring service (e.g. breakLooseTorqueExceeded is false when
    // breakLooseTorqueHighlyExceeded is true).
    const DEVIATION_TYPES = [
        {
            test:   d => d.backlashStandardExceeded || d.backlashStandardHighlyExceeded,
            name:   'Flankenspiel Standard',
            unit:   "arcmin",
            actual: d => d.backlashMax,
            limit:  d => d.backlashSetMax,
        },
        {
            test:   d => d.backlashReducedExceeded || d.backlashReducedHighlyExceeded,
            name:   'Flankenspiel Reduziert',
            unit:   "arcmin",
            actual: d => d.backlashMax,
            limit:  d => d.backlashSetMax,
        },
        {
            test:   d => d.breakLooseTorqueExceeded || d.breakLooseTorqueHighlyExceeded,
            name:   'Losbrechmoment',
            unit:   'Nm',
            actual: d => d.breakLooseTorque,
            limit:  d => d.breakLooseTorqueSetMax,
        },
        {
            test:   d => d.noLoadTorqueExceeded || d.noLoadTorqueHighlyExceeded,
            name:   'Leerlaufdrehmoment',
            unit:   'Nm',
            actual: d => d.noLoadTorque,
            limit:  d => d.noLoadTorqueSetMax,
        },
        {
            test:   d => d.soundLevelExceeded || d.soundLevelHighlyExceeded,
            name:   'Geräuschpegel',
            unit:   'dB',
            actual: d => Math.max(d.soundLevelClockwise, d.soundLevelCounterClockwise),
            limit:  d => d.soundLevelSetMax,
        },
    ];

    // ── Formatting helpers ────────────────────────────────────────────────────

    function formatDate(isoString) {
        return new Date(isoString).toLocaleString();
    }

    function formatApprovedDate(isoString) {
        if (!isoString) return '';
        const fmt = window.SAP_DATE_FORMAT || 'dd.MM.yyyy';
        const d   = new Date(isoString);
        return fmt
            .replace('dd',   String(d.getDate()).padStart(2, '0'))
            .replace('MM',   String(d.getMonth() + 1).padStart(2, '0'))
            .replace('yyyy', String(d.getFullYear()));
    }

    // Format a decimal to at most 2 significant fractional digits, no trailing zeros.
    function formatDecimal(v) {
        if (typeof v !== 'number') return String(v ?? '');
        return parseFloat(v.toFixed(2)).toString();
    }

    function escapeHtml(s) {
        return String(s)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    // ── SAP copy ─────────────────────────────────────────────────────────────

    // Build a single SAP copy text for one approved deviation record.
    // All exceeded types are combined as one comma-separated {DeviationTypes} value.
    function buildSapCopyText(deviation) {
        const outerTemplate = window.SAP_COPY_TEMPLATE;
        const typeSegment   = window.SAP_TYPE_SEGMENT;
        if (!outerTemplate || !typeSegment) return null;

        const exceedingTypes = DEVIATION_TYPES.filter(t => t.test(deviation));
        if (exceedingTypes.length === 0) return null;

        const segments = exceedingTypes.map(t =>
            typeSegment
                .replace('{DeviationType}', t.name)
                .replace('{LimitValue}',    formatDecimal(t.limit(deviation)))
                .replace('{ActualValue}',   formatDecimal(t.actual(deviation)))
                .replace(/\{Unit\}/g,       t.unit)
        );

        // {CommentSection} expands to " (Kommentar: text)" when a comment is present, otherwise "".
        const commentSection = deviation.comments
            ? ` (Kommentar: ${deviation.comments})`
            : '';

        return outerTemplate
            .replace('{Serial}',          deviation.serial ?? '')
            .replace('{DeviationTypes}',  segments.join(', '))
            .replace('{ApprovedBy}',      deviation.approvedBy ?? '')
            .replace('{ApprovedDate}',    formatApprovedDate(deviation.approvedAt))
            .replace('{CommentSection}',  commentSection)
            .replace('{CurrentUser}',     window.SAP_CURRENT_USER ?? '');
    }

    function updateSapCopySection(deviations) {
        const section = document.getElementById('sap-copy-section');
        if (!section) return;

        const approved = deviations.filter(d => d.isApproved);
        if (approved.length === 0) {
            section.innerHTML = '<p class="text-muted"><em>Keine freigegebenen Abweichungen heute.</em></p>';
            return;
        }

        const cards = approved.map(deviation => {
            const text = buildSapCopyText(deviation);
            if (!text) return '';

            const safeText  = escapeHtml(text);
            const safeLabel = escapeHtml(`ID ${deviation.id} \u2014 ${deviation.serial} \u2014 ${deviation.materialText ?? deviation.material}`);
            return `<div class="card mb-2">
                <div class="card-body py-2 px-3">
                    <div class="small text-muted mb-1">${safeLabel}</div>
                    <div class="input-group input-group-sm">
                        <input type="text" class="form-control font-monospace" value="${safeText}" readonly data-copy-text="${safeText}">
                        <button class="btn btn-outline-secondary" type="button" title="Kopieren" data-copy-text="${safeText}">📋</button>
                    </div>
                </div>
            </div>`;
        }).filter(Boolean);

        section.innerHTML = cards.length > 0
            ? cards.join('')
            : '<p class="text-muted"><em>Keine freigegebenen Abweichungen heute.</em></p>';
    }

    // ── Deviations table ──────────────────────────────────────────────────────

    function buildStateBadges(d) {
        let html = '';
        if      (d.isApproved)            html += '<span class="badge bg-success">Freigegeben</span> ';
        else if (d.isRejected)            html += '<span class="badge bg-danger">Abgelehnt</span> ';
        else if (d.isSent)                html += '<span class="badge bg-info">Gesendet</span> ';
        else                              html += '<span class="badge bg-secondary">Neu</span> ';
        if (d.isFullyProcessed)           html += '<span class="badge bg-primary">Verarbeitet</span> ';
        if (d.isAcknowledgedByWorker)     html += '<span class="badge bg-dark">Bestätigt</span>';
        return html;
    }

    function buildRow(d) {
        const base = window.APP_BASE ?? '';
        const criticalCell = d.isCritical
            ? '<span title="Stark überschritten" style="font-size: 1.1rem;">⚠️</span>'
            : '';
        return `<tr>
            <td>${d.id}</td>
            <td>${formatDate(d.timestamp)}</td>
            <td>${d.recordId}</td>
            <td>${d.device}</td>
            <td>${d.serial}</td>
            <td>${d.material}</td>
            <td class="text-center" style="width: 1px; white-space: nowrap;">${criticalCell}</td>
            <td>${buildStateBadges(d)}</td>
            <td><a class="btn btn-sm btn-primary" href="${base}/Deviation/${d.id}">Öffnen</a></td>
        </tr>`;
    }

    function updateTable(deviations) {
        const tbody = document.getElementById('deviations-tbody');
        if (!tbody) return;

        if (deviations.length === 0) {
            tbody.innerHTML = '<tr><td colspan="9" class="text-muted"><em>Keine Abweichungen gefunden.</em></td></tr>';
            return;
        }

        tbody.innerHTML = deviations.map(buildRow).join('');
    }

    // ── Connection ────────────────────────────────────────────────────────────

    function setupClipboardDelegation() {
        const section = document.getElementById('sap-copy-section');
        if (!section) return;
        section.addEventListener('click', e => {
            const btn = e.target.closest('[data-copy-text]');
            if (!btn || btn.tagName !== 'BUTTON') return;
            navigator.clipboard.writeText(btn.dataset.copyText).then(() => {
                const original = btn.textContent;
                btn.textContent = '✓';
                setTimeout(() => { btn.textContent = original; }, 1500);
            });
        });
    }

    function connect() {
        const source = new EventSource(streamUrl);

        source.addEventListener('update', (e) => {
            try {
                const deviations = JSON.parse(e.data);
                updateTable(deviations);
                updateSapCopySection(deviations);
            } catch (err) {
                console.error('Failed to parse deviation stream data', err);
            }
        });

        source.onerror = () => {
            if (source.readyState === EventSource.CLOSED) {
                // Session expired or server gone — reload to trigger auth redirect
                setTimeout(() => window.location.reload(), 3000);
            }
        };
    }

    document.addEventListener('DOMContentLoaded', () => {
        setupClipboardDelegation();
        connect();
    });
})();
