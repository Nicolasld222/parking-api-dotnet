const $ = id => document.getElementById(id);
const dinero = v => '$ ' + v.toLocaleString('es-CO', { maximumFractionDigits: 2 });
const hora = f => new Date(f).toLocaleString('es-CO', { dateStyle: 'short', timeStyle: 'short' });

function tiempo(desde) {
  const min = Math.max(0, Math.floor((Date.now() - new Date(desde)) / 60_000));
  const dias = Math.floor(min / 1440), horas = Math.floor(min / 60) % 24;
  if (dias) return `${dias} d ${horas} h`;
  return horas ? `${horas} h ${min % 60} min` : `${min} min`;
}

async function api(ruta, metodo = 'GET', cuerpo) {
  let r;
  try {
    r = await fetch('/api' + ruta, {
      method: metodo,
      headers: cuerpo ? { 'Content-Type': 'application/json' } : {},
      body: cuerpo ? JSON.stringify(cuerpo) : undefined
    });
  } catch {
    throw new Error('No hay conexión con el programa. Revisa que siga abierto.');
  }
  const datos = await r.json().catch(() => ({}));
  if (!r.ok) throw new Error(datos.detail || 'No se pudo completar la acción.');
  return datos;
}

let ocultarAviso;
function avisar(texto, error = false) {
  clearTimeout(ocultarAviso);
  $('aviso').hidden = false;
  $('aviso').classList.toggle('error', error);
  $('aviso-texto').textContent = texto;
  // Los errores se quedan hasta que alguien los cierre.
  if (!error) ocultarAviso = setTimeout(() => $('aviso').hidden = true, 6000);
}
$('aviso-cerrar').onclick = () => $('aviso').hidden = true;

// Ejecuta una acción y muestra su error, si lo hay.
const intentar = accion => async evento => {
  evento?.preventDefault?.();
  try { await accion(evento); } catch (e) { avisar(e.message, true); }
};

function crear(etiqueta, texto = '', clase = '') {
  const e = document.createElement(etiqueta);
  e.textContent = texto;
  e.className = clase;
  return e;
}

// El título se muestra en pantallas pequeñas, donde la tabla no tiene encabezado.
function celda(texto, clase = '', titulo = '') {
  const td = crear('td', texto, clase);
  if (titulo) td.dataset.titulo = titulo;
  return td;
}

function celdaPlaca(placa) {
  const td = crear('td');
  td.append(crear('span', placa, 'placa'));
  return td;
}

function llenar(tbody, filas, vacio, columnas) {
  if (!filas.length) {
    const td = crear('td', vacio, 'vacio');
    td.colSpan = columnas;
    filas = [[td]];
  }
  tbody.replaceChildren(...filas.map(celdas => {
    const tr = document.createElement('tr');
    tr.append(...celdas);
    return tr;
  }));
}

const plurales = { Carro: 'Carros', Moto: 'Motos', Bicicleta: 'Bicicletas' };
const MAXIMO_CELDAS = 60;
const ocupadosAntes = {};

// Dibuja una celda por cupo; si son demasiados usa una barra.
function dibujarCupo({ tipo, total, ocupados, disponibles }) {
  const li = crear('li', '', disponibles ? '' : 'lleno');
  li.append(
    crear('h2', plurales[tipo] ?? tipo),
    crear('p', disponibles ? `${disponibles} de ${total} libres` : 'Sin cupos'));

  const conBarra = total > MAXIMO_CELDAS;
  const dibujo = crear('div', '', conBarra ? 'barra' : 'celdas');
  dibujo.setAttribute('aria-hidden', 'true');
  if (conBarra) {
    const lleno = crear('span');
    lleno.style.width = Math.min(100, ocupados / total * 100) + '%';
    dibujo.append(lleno);
  } else {
    const antes = ocupadosAntes[tipo] ?? ocupados;
    for (let i = 0; i < total; i++)
      dibujo.append(crear('span', '', i >= ocupados ? '' : i >= antes ? 'ocupada nueva' : 'ocupada'));
  }
  ocupadosAntes[tipo] = ocupados;
  li.append(dibujo);
  return li;
}

async function refrescar() {
  const fecha = $('fecha').value;
  const [cupos, activos, reporte] = await Promise.all([
    api('/cupos'), api('/tickets/activos'), api('/reportes/diario' + (fecha ? '?fecha=' + fecha : ''))
  ]);

  $('cupos').replaceChildren(...cupos.map(dibujarCupo));

  llenar($('activos'), activos.map(t => {
    const boton = crear('button', 'Dar salida', 'suave');
    boton.setAttribute('aria-label', 'Dar salida a ' + t.placa);
    boton.onclick = intentar(() => cobrar(t.placa));
    const accion = crear('td', '', 'num');
    accion.append(boton);
    return [
      celdaPlaca(t.placa), celda(t.tipo), celda(hora(t.ingresoUtc), '', 'Ingreso'),
      celda(tiempo(t.ingresoUtc), '', 'Tiempo'), celda(dinero(t.valor), 'num fuerte'), accion
    ];
  }), 'No hay vehículos adentro. Escribe una placa para registrar el primero.', 6);

  $('fecha').value = reporte.fecha;
  $('total-dia').textContent = dinero(reporte.totalRecaudado);
  $('salidas-dia').textContent = reporte.salidas === 1 ? 'en 1 salida' : `en ${reporte.salidas} salidas`;
  llenar($('salidas'), reporte.tickets.map(t => [
    celdaPlaca(t.placa), celda(t.tipo), celda(hora(t.ingresoUtc), '', 'Ingreso'),
    celda(hora(t.salidaUtc), '', 'Salida'), celda(dinero(t.valor), 'num fuerte')
  ]), 'No hubo salidas este día.', 5);
}

async function cobrar(placa) {
  const t = await api('/tickets/' + placa);
  $('cobro-placa').textContent = t.placa;
  $('cobro-tipo').textContent = t.tipo;
  $('cobro-ingreso').textContent = hora(t.ingresoUtc);
  $('cobro-tiempo').textContent = tiempo(t.ingresoUtc);
  $('cobro-total').textContent = dinero(t.valor);
  $('cobro').returnValue = 'no';
  $('cobro').onclose = intentar(async () => {
    if ($('cobro').returnValue !== 'si') return;
    const s = await api(`/tickets/${placa}/salida`, 'POST');
    avisar(`Salida de ${s.placa} registrada. Cobrar ${dinero(s.valor)}.`);
    await refrescar();
  });
  $('cobro').showModal();
}

async function cargarTarifas() {
  const campos = [['valorHora', 'Valor hora'], ['valorMaximoDia', 'Máximo por día'], ['minutosGracia', 'Minutos de gracia'], ['cupos', 'Cupos']];
  $('tarifas').replaceChildren(...(await api('/tarifas')).map(t => {
    const form = document.createElement('form');
    form.append(crear('h2', t.tipo));
    for (const [nombre, texto] of campos) {
      const input = document.createElement('input');
      Object.assign(input, { type: 'number', name: nombre, min: 0, required: true, value: t[nombre] });
      const label = crear('label', texto);
      label.append(input);
      form.append(label);
    }
    form.append(crear('button', 'Guardar', 'suave'));
    form.onsubmit = intentar(async () => {
      await api('/tarifas/' + t.tipo, 'PUT', Object.fromEntries(campos.map(([n]) => [n, Number(form.elements[n].value)])));
      avisar(`Tarifa de ${t.tipo} guardada.`);
      await refrescar();
    });
    return form;
  }));
}

// Pestañas: clic, o flechas izquierda y derecha con el teclado.
const pestanas = [...document.querySelectorAll('[role=tab]')];
function abrirPestana(elegida) {
  for (const p of pestanas) {
    const activa = p === elegida;
    p.setAttribute('aria-selected', activa);
    p.tabIndex = activa ? 0 : -1;
    $(p.getAttribute('aria-controls')).hidden = !activa;
  }
}
pestanas.forEach((p, i) => {
  p.onclick = () => abrirPestana(p);
  p.onkeydown = e => {
    const paso = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (!paso) return;
    const otra = pestanas[(i + paso + pestanas.length) % pestanas.length];
    abrirPestana(otra);
    otra.focus();
  };
});

$('ingreso').onsubmit = intentar(async () => {
  const f = $('ingreso').elements;
  const t = await api('/tickets', 'POST', { placa: f.placa.value, tipo: f.tipo.value });
  avisar(`Ingreso de ${t.placa} registrado.`);
  f.placa.value = '';
  f.placa.focus();
  await refrescar();
});
$('fecha').onchange = intentar(refrescar);

intentar(async () => { await refrescar(); await cargarTarifas(); })();
setInterval(intentar(refrescar), 60_000);
