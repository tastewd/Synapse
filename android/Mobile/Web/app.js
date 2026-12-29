'use strict';
const $ = s => document.querySelector(s);
const app = $('#app'), notice = $('#status'), busy = $('#busy');
let current = '', waiting = '', dirty = false, offset = 0, searchPosition = -1;
let busyTimer, statusTimer, draftTimer, searchTimer;
for (let n=0; n<11; ++n) {
    const path = document.createElementNS('http://www.w3.org/2000/svg','path');
    path.setAttribute('d','M-80 '+(644+19*n)+' C230 '+(555+15*n)+' 314 '+(825-5*n)+' 620 '+(710-9*n)+
        ' C885 '+(603-12*n)+' 874 '+(345+12*n)+' 1130 '+(355-18*n));
    path.setAttribute('fill','none');
    path.style.stroke = n<5 ? 'var(--good)' : 'var(--accent)';
    path.style.opacity = '.12';
    $('#waves').append(path);
    if (n%2===0) {
        const pt = path.getPointAtLength(path.getTotalLength()*(.22+.069*n));
        const dot = document.createElementNS(path.namespaceURI,'circle');
        dot.setAttribute('r',n%4===0?'3.5':'2');
        dot.setAttribute('cx',pt.x); dot.setAttribute('cy',pt.y);
        dot.style.fill = 'var(--accent)'; dot.style.opacity='.32';
        $('#waves').append(dot);
    }
}

function progress(message) {
    $('#busy span').textContent = message;
    busy.hidden = false;
}

function dispatch(id, keep=false) {
    if (current) {
        if (current==='draft' && id!=='draft') waiting=id;
        return;
    }
    clearTimeout(searchTimer);
    clearTimeout(draftTimer);
    current = id;
    offset = keep ? $('main').scrollTop : 0;
    notice.hidden = true;
    const values = Object.create(null);
    app.querySelectorAll('input,select,textarea').forEach(e => {
        if (e.type!=='checkbox' || e.checked) values[e.name] = e.value;
    });
    if (id==='draft') dirty=false;
    else {
        app.classList.remove('open');
        app.style.pointerEvents='none';
        if (id!=='init') busyTimer = setTimeout(()=>progress('Working…'),420);
    }
    SynapseHost.dispatch(id, JSON.stringify(values));
}

function receive(result) {
    const id = current;
    current='';
    clearTimeout(busyTimer);
    busy.hidden = true;
    app.style.pointerEvents='';
    if (result.html) {
        const root = document.documentElement;
        root.classList.toggle('dark', result.dark);
        root.classList.toggle('reduced', result.reduced);
        dirty = false;
        clearTimeout(draftTimer);
        app.innerHTML = result.html;
        if (offset) $('main').scrollTop=offset;
        if ($('#feed')) $('main').scrollTop=$('main').scrollHeight;
        if ($('#sources')) selection();
        if (searchPosition>=0 && $('[data-search]')) {
            const field=$('[data-search]');
            field.focus({preventScroll:true});
            field.setSelectionRange(searchPosition,searchPosition);
        }
        if (id==='init' && !result.reduced) {
            const cover=document.createElement('div');
            cover.id='intro';
            cover.innerHTML='<i style="--a:-22deg"></i><i style="--a:16deg"></i><i style="--a:47deg"></i><strong>Synapse</strong>';
            cover.prepend($('.brand .mark').cloneNode(true));
            cover.onclick=()=>cover.remove();
            document.body.append(cover);
            setTimeout(()=>cover.remove(),1400);
        }
        tick();
    }
    searchPosition=-1;
    if (result.status==='Autosaved' && $('#saved')) $('#saved').textContent=result.status;
    else if (result.status) {
        notice.textContent=result.status;
        notice.hidden=false;
        clearTimeout(statusTimer);
        if (id==='init' && !result.html) {
            const retry=document.createElement('button');
            retry.textContent='Retry';
            retry.onclick=()=>dispatch('init');
            $('.loading').append(retry);
        } else statusTimer=setTimeout(()=>notice.hidden=true, result.status.length>100 ? 15000 : 5500);
    }
    if (waiting) {
        const next=waiting;
        waiting='';
        if (!result.html) dispatch(next);
    }
}

function back() {
    if ($('#intro')) $('#intro').remove();
    else if (app.classList.contains('open')) app.classList.remove('open');
    else if (!busy.hidden) SynapseHost.dispatch('cancel','{}');
    else dispatch('back');
}
function flushDraft() {
    if (dirty && !current) dispatch('draft');
}
function tick() {
    const clock=$('#clock');
    if (!clock) return;
    const n=Math.max(0,Math.ceil((Number(clock.dataset.end)-Date.now())/1000));
    clock.textContent=[Math.floor(n/3600),Math.floor(n/60)%60,n%60].map(v=>String(v).padStart(2,'0')).join(':');
    if (!n && !current) {
        $('[name=response]').readOnly=true;
        dispatch('timeout');
    }
}
function selection(toggle=false) {
    const controls=Array.from(document.querySelectorAll('#sources input'));
    if (toggle) {
        const check=controls.some(c=>!c.checked);
        controls.forEach(c=>c.checked=check);
    }
    const n=controls.filter(c=>c.checked).length;
    $('#sourceCount').textContent='Sources · '+n+' of '+controls.length;
    $('#toggleAll').textContent= n===controls.length ? 'Clear all' : 'Select all';
    $('#generate').disabled=!n;
}
document.addEventListener('click',event=>{
    const button=event.target.closest('button');
    if (event.target===notice) notice.hidden=true;
    if (event.target.id==='shade') app.classList.remove('open');
    if (!button) return;
    if (button.id==='cancel') SynapseHost.dispatch('cancel','{}');
    if (button.id==='menu') app.classList.add('open');
    if (button.id==='toggleAll') selection(true);
    if (button.dataset.toggle) {
        const area=document.getElementById(button.dataset.toggle);
        area.hidden=!area.hidden;
        if (!area.hidden) area.scrollIntoView({block:'nearest'});
    }
    if (button.dataset.act) dispatch(button.dataset.act,button.hasAttribute('data-keep'));
});
document.addEventListener('input',e=>{
    const field=e.target;
    if (field.name==='response') {
        dirty=true;
        $('#saved').textContent='';
        clearTimeout(draftTimer);
        draftTimer=setTimeout(flushDraft,350);
    }
    if (field.dataset.search && !e.isComposing) {
        clearTimeout(searchTimer);
        searchTimer=setTimeout(()=>{
            searchPosition=field.selectionStart;
            dispatch(field.dataset.search,true);
        },380);
    }
});
document.addEventListener('change',e=>{
    if (e.target.dataset.change) dispatch(e.target.dataset.change);
    if (e.target.type==='checkbox') selection();
});
document.addEventListener('keydown',e=>{
    if (e.repeat || e.isComposing || e.ctrlKey || e.shiftKey || e.altKey || e.metaKey) return;
    if (e.key==='Escape') { back(); return; }
    if (e.target.matches('input,textarea,select')) {
        if (e.key==='Enter' && $('[data-enter]') && ['question','answer'].includes(e.target.name)) {
            e.preventDefault(); $('[data-enter]').click();
        }
        return;
    }
    if (e.target.matches('button') && e.key===' ') return;
    const key=e.key===' ' ? 'space' : e.key;
    if (/^(space|[1-9])$/.test(key)) {
        const action=$('[data-key="'+key+'"]');
        if (action) { e.preventDefault(); action.click(); }
    }
});
document.addEventListener('visibilitychange',()=>document.hidden ? flushDraft() : tick());
setInterval(tick,500);
dispatch('init');
