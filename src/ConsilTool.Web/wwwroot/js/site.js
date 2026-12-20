// ConsilTool: comportamento comum (menu lateral, toasts e confirmação).
(function () {
  const corpo = document.body;
  const chave = 'ct-sidebar-recolhida';

  // Menu lateral: em desktop recolhe para ícones (memorizado); em ecrãs pequenos abre por cima
  if (localStorage.getItem(chave) === '1') corpo.classList.add('sidebar-recolhida');
  const botao = document.getElementById('btnMenu');
  if (botao) botao.addEventListener('click', () => {
    if (window.matchMedia('(max-width: 991.98px)').matches) corpo.classList.toggle('sidebar-aberta');
    else localStorage.setItem(chave, corpo.classList.toggle('sidebar-recolhida') ? '1' : '0');
  });
  const fundo = document.getElementById('fundoMenu');
  if (fundo) fundo.addEventListener('click', () => corpo.classList.remove('sidebar-aberta'));

  // Toast: tipo 'ok' desaparece sozinho; 'erro' fica até ser fechado
  window.ctToast = function (mensagem, tipo) {
    const caixa = document.getElementById('ctToasts');
    if (!caixa || !window.bootstrap) return;
    const erro = tipo === 'erro';
    const el = document.createElement('div');
    el.className = 'toast align-items-center show ' + (erro ? 'ct-toast-erro' : 'ct-toast-ok');
    el.setAttribute('role', erro ? 'alert' : 'status');
    el.innerHTML = '<div class="d-flex"><div class="toast-body"><i class="bi ' + (erro ? 'bi-exclamation-triangle-fill text-danger' : 'bi-check-circle-fill text-success') +
      ' me-2"></i><span></span></div><button type="button" class="btn-close me-2 m-auto" data-bs-dismiss="toast" aria-label="Fechar"></button></div>';
    el.querySelector('span').textContent = mensagem;                  // textContent: sem HTML injetado
    caixa.appendChild(el);
    new bootstrap.Toast(el, { autohide: !erro, delay: 4500 }).show();
    el.addEventListener('hidden.bs.toast', () => el.remove());
  };
  const dados = document.getElementById('ctToastDados');             // mensagens vindas do TempData
  if (dados) {
    if (dados.dataset.ok) window.ctToast(dados.dataset.ok, 'ok');
    if (dados.dataset.erro) window.ctToast(dados.dataset.erro, 'erro');
  }

  // Confirmação (modal partilhado): ctConfirmar(texto) devolve uma promessa true/false;
  // <form data-confirmar="Texto"> usa-a automaticamente antes de submeter
  const modalEl = document.getElementById('ctConfirmar');
  let resolver = null, confirmado = false;
  const modal = modalEl && window.bootstrap ? new bootstrap.Modal(modalEl) : null;
  window.ctConfirmar = function (texto) {
    if (!modal) return Promise.resolve(window.confirm(texto));
    return new Promise(res => { resolver = res; confirmado = false; modalEl.querySelector('.ct-confirmar-texto').textContent = texto; modal.show(); });
  };
  if (modal) {
    modalEl.querySelector('.ct-confirmar-ok').addEventListener('click', () => { confirmado = true; modal.hide(); });
    modalEl.addEventListener('hidden.bs.modal', () => { if (resolver) { const r = resolver; resolver = null; r(confirmado); } });
    document.addEventListener('submit', function (e) {
      const f = e.target;
      if (!(f instanceof HTMLFormElement) || !f.dataset.confirmar || f.dataset.confirmado) return;
      e.preventDefault();
      ctConfirmar(f.dataset.confirmar).then(ok => { if (ok) { f.dataset.confirmado = '1'; f.requestSubmit(); } });
    });
  }

  // Selects com pesquisa (Tom Select): <select data-pesquisa> fica pesquisável
  window.ctSelectPesquisa = function (sel, opcoes) {
    return window.TomSelect ? new TomSelect(sel, Object.assign({ allowEmptyOption: true, maxOptions: null, placeholder: '— escolha —' }, opcoes || {})) : null;
  };
})();
