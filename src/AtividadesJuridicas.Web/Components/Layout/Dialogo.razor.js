// O diálogo do design system (aj-dialogo). showModal() deixa o resto da página inerte e prende o foco na caixa; o
// ::backdrop vela a tela. Quem fecha é o componente: o cancel do navegador (Esc, voltar do Android), com o foco onde
// estiver, é recusado aqui e repassado ao .NET, que pede para fechar (ou não, com uma ação em curso) e tira o <dialog> da
// página. Quando o navegador não deixa recusar o cancel (o Esc repetido sem outro gesto no meio), ele fecha a caixa
// sozinho: o close avisa o .NET, que a reabre (com uma ação em curso) ou conta como pedido de fechar.
//
// O "voltar" do aparelho ou do navegador fecha só o diálogo: ao abrir, uma entrada com a mesma URL vai para o histórico;
// o voltar a consome (popstate) e o .NET fecha o diálogo, ou, com uma ação em curso, a entrada volta. Fechado de outro
// jeito, o .NET pede para soltar a entrada, que sai com history.back() se ainda for a atual. Um diálogo aberto por vez.
const vigiados = new WeakSet();
let atual = null;

function empilhar(aberto) {
    history.pushState({ ...(history.state ?? {}), ajDialogo: aberto.marca }, "", location.href);
}

function aoVoltar() {
    const aberto = atual;
    if (!aberto || history.state?.ajDialogo === aberto.marca) return;

    aberto.componente.invokeMethodAsync("VoltouPeloHistorico")
        .then(fechou => { if (!fechou && atual === aberto) empilhar(aberto); })
        .catch(() => { });
}

export function abrir(dialogo, componente) {
    if (!dialogo || !dialogo.isConnected) return;

    if (!vigiados.has(dialogo)) {
        dialogo.addEventListener("cancel", evento => {
            evento.preventDefault();
            componente?.invokeMethodAsync("PedirParaFechar").catch(() => { });
        });
        // O Blazor tira o <dialog> da página ao fechar: um close com ele ainda na página foi o navegador.
        dialogo.addEventListener("close", () => {
            if (dialogo.isConnected) componente?.invokeMethodAsync("FechouPeloNavegador").catch(() => { });
        });
        vigiados.add(dialogo);
    }
    if (!dialogo.open) dialogo.showModal();

    if (componente && atual?.dialogo !== dialogo) {
        if (!atual) window.addEventListener("popstate", aoVoltar);
        // A marca distingue esta entrada das que sobraram no histórico de outra carga da página.
        atual = { dialogo, componente, marca: `${Date.now()}-${Math.random()}` };
        empilhar(atual);
    }

    // O foco vai ao primeiro campo do corpo (os campos ocultos do formulário ficam de fora); sem campo, ao primeiro botão
    // do rodapé.
    const alvo = dialogo.querySelector(".aj-dialogo__corpo :is(input:not([type=hidden]), textarea, select):not(:disabled)")
        ?? dialogo.querySelector(".aj-dialogo__rodape :is(button, a[href]):not(:disabled)");
    alvo?.focus();
}

// Fechado pelo componente (Voltar, Esc, gravou) ou descartado: a entrada do histórico sai, se ainda for a atual (depois
// de um voltar ou de uma navegação para outra tela, não é, e o histórico fica como está).
export function soltar() {
    const aberto = atual;
    if (!aberto) return;

    atual = null;
    window.removeEventListener("popstate", aoVoltar);
    if (history.state?.ajDialogo === aberto.marca) history.back();
}

// Volta a abrir a caixa que o navegador fechou durante uma ação em curso. O foco fica com o showModal (o primeiro item
// focável), sem mexer no que foi digitado.
export function reabrir(dialogo) {
    if (dialogo && dialogo.isConnected && !dialogo.open) dialogo.showModal();
}
