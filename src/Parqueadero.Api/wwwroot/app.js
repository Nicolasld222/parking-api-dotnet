const $ = id => document.getElementById(id);
const dinero = v => '$ ' + v.toLocaleString('es-CO', { maximumFractionDigits: 2 });
const hora = f => new Date(f).toLocaleString('es-CO', { dateStyle: 'short', timeStyle: 'short' });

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

function avisar(texto, error = false) {
  $('aviso').textContent = texto;
  $('aviso').classList.toggle('error', error);
}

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

async function refrescar() {
  const fecha = $('fecha').value;
  const [cupos, activos, reporte] = await Promise.all([
    api('/cupos'), api('/tickets/activos'), api('/reportes/diario' + (fecha ? '?fecha=' + fecha : ''))
  ]);

  $('cupos').replaceChildren(...cupos.map(c => {
    const li = document.createElement('li');
    li.append(crear('strong', c.disponibles), `${c.tipo} de ${c.total}`);
    return li;
  }));

  llenar($('activos'), activos.map(t => {
    const boton = crear('button', 'Dar salida');
    boton.setAttribute('aria-label', 'Dar salida a ' + t.placa);
    boton.onclick = intentar(() => cobrar(t.placa));
    const accion = crear('td', '', 'num');
    accion.append(boton);
    return [crear('td', t.placa), crear('td', t.tipo), crear('td', hora(t.ingresoUtc)), crear('td', dinero(t.valor), 'num'), accion];
  }), 'No hay vehículos adentro.', 5);

  $('fecha').value = reporte.fecha;
  $('recaudo').textContent = `${dinero(reporte.totalRecaudado)} en ${reporte.salidas} salida(s)`;
  llenar($('salidas'), reporte.tickets.map(t => [
    crear('td', t.placa), crear('td', t.tipo), crear('td', hora(t.ingresoUtc)), crear('td', hora(t.salidaUtc)), crear('td', dinero(t.valor), 'num')
  ]), 'No hubo salidas este día.', 5);
}

async function cobrar(placa) {
  const t = await api('/tickets/' + placa);
  $('detalle').textContent = `${t.placa}, ${t.tipo}. Ingresó: ${hora(t.ingresoUtc)}`;
  $('total').textContent = dinero(t.valor);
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
    form.append(crear('strong', t.tipo));
    for (const [nombre, texto] of campos) {
      const input = document.createElement('input');
      Object.assign(input, { type: 'number', name: nombre, min: 0, required: true, value: t[nombre] });
      const label = crear('label', texto);
      label.append(input);
      form.append(label);
    }
    form.append(crear('button', 'Guardar'));
    form.onsubmit = intentar(async () => {
      await api('/tarifas/' + t.tipo, 'PUT', Object.fromEntries(campos.map(([n]) => [n, Number(form.elements[n].value)])));
      avisar(`Tarifa de ${t.tipo} guardada.`);
      await refrescar();
    });
    return form;
  }));
}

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
