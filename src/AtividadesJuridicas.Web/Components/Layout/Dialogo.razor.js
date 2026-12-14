// O diálogo do design system (aj-dialogo). showModal() deixa o resto da página inerte e prende o foco na caixa; o
// ::backdrop vela a tela. Quem fecha é o componente: o cancel do navegador (Esc, voltar do Android), com o foco onde
// estiver, é recusado aqui e repassado ao .NET, que pede para fechar (ou não, com uma ação em curso) e tira o <dialog> da
// página. Quando o navegador não deixa recusar o cancel (o Esc repetido sem outro gesto no meio), ele fecha a caixa
// sozinho: o close avisa o .NET, que a reabre se o diálogo continua aberto lá.
//
// O "voltar" do aparelho ou do navegador fecha só o diálogo: ao abrir, uma entrada com a mesma URL e a marca da abertura
// vai para o histórico; o voltar a consome (popstate) e o .NET fecha o diálogo. Com uma ação em curso (ocupar), a
// entrada volta na hora, sem esperar o .NET, para dois toques rápidos no voltar não saírem da tela. Fechado de outro
// jeito, o .NET pede para soltar a entrada daquela marca, que sai com history.back() se ainda for a atual. Um diálogo
// aberto por vez tem a entrada: abrir outro por cima não empilha a dele, e soltar uma marca que não é a atual não faz nada.
//
// Limitações conhecidas: recarregar a página ou ir para outra tela com o diálogo aberto deixa a entrada dele no
// histórico (um voltar a mais na mesma tela); e uma tela com NavigationLock (LocationChanging) não deve usar o diálogo,
// porque o Blazor desfaz a navegação pelo _index da entrada, que é o mesmo da tela.
const vigiados = new WeakSet();
let atual = null;
let voltando = null;

function empilhar(aberto) {
    history.pushState({ ...(history.state ?? {}), ajDialogo: aberto.marca }, "", location.href);
}

function aoVoltar() {
    const aberto = atual;
    if (!aberto || history.state?.ajDialogo === aberto.marca) return;

    if (aberto.ocupado) {
        empilhar(aberto);
        return;
    }
    aberto.componente.invokeMethodAsync("VoltouPeloHistorico")
        .then(fechou => { if (!fechou && atual === aberto) empilhar(aberto); })
        .catch(() => { });
}

// O history.back() de um soltar anterior ainda não terminou: o pushState de agora iria para a frente da entrada velha, e
// a volta atrasada pareceria um voltar no diálogo novo. Espera a volta (ou um tempo curto, se ela não vier).
function esperarAVolta() {
    return voltando ?? Promise.resolve();
}

export async function abrir(dialogo, componente, marca, ocupado) {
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

    // O foco vai ao primeiro campo do corpo (os campos ocultos do formulário ficam de fora); sem campo, ao primeiro botão
    // do rodapé.
    const alvo = dialogo.querySelector(".aj-dialogo__corpo :is(input:not([type=hidden]), textarea, select):not(:disabled)")
        ?? dialogo.querySelector(".aj-dialogo__rodape :is(button, a[href]):not(:disabled)");
    alvo?.focus();

    if (!componente || !marca) return;

    // Um diálogo que fechou e saiu da página no mesmo desenho em que este abriu, antes do soltar dele chegar: este herda
    // a entrada (o soltar com a marca velha não faz nada).
    if (atual && !atual.dialogo.isConnected && history.state?.ajDialogo === atual.marca) {
        atual = { dialogo, componente, marca, ocupado: !!ocupado };
        history.replaceState({ ...history.state, ajDialogo: marca }, "", location.href);
        return;
    }
    if (atual) return;

    await esperarAVolta();
    if (atual || !dialogo.isConnected) return;

    atual = { dialogo, componente, marca, ocupado: !!ocupado };
    window.addEventListener("popstate", aoVoltar);
    empilhar(atual);
}

export function ocupar(marca, ocupado) {
    if (atual?.marca === marca) atual.ocupado = !!ocupado;
}

// Fechado pelo componente (Voltar, Esc, gravou) ou descartado: a entrada do histórico daquela abertura sai, se ainda for a
// atual (depois de um voltar ou de uma navegação para outra tela, não é, e o histórico fica como está).
export function soltar(marca) {
    const aberto = atual;
    if (!aberto || aberto.marca !== marca) return;

    atual = null;
    window.removeEventListener("popstate", aoVoltar);
    if (history.state?.ajDialogo !== marca) return;

    voltando = new Promise(resolver => {
        const terminar = () => {
            window.removeEventListener("popstate", terminar);
            clearTimeout(limite);
            voltando = null;
            resolver();
        };
        const limite = setTimeout(terminar, 1000);
        window.addEventListener("popstate", terminar);
    });
    history.back();
}

// Volta a abrir a caixa que o navegador fechou com o diálogo ainda aberto no .NET. O foco fica com o showModal (o
// primeiro item focável), sem mexer no que foi digitado.
export function reabrir(dialogo) {
    if (dialogo && dialogo.isConnected && !dialogo.open) dialogo.showModal();
}
