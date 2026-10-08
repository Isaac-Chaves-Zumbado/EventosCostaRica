// Mapa de asientos (spec 005, research R5 y R6).
// La garantía de "un asiento, un boleto" está en el servidor; aquí solo se guía al usuario
// y se refresca la disponibilidad cada 15 s mientras la pestaña está visible.
document.addEventListener('alpine:init', function () {
    var INTERVALO_MS = 15000;

    Alpine.data('mapaAsientos', function (config) {
        return {
            zonas: config.zonas,
            vendidos: config.vendidos,
            seleccion: config.seleccion,
            admiteVentas: true,
            mensaje: null,
            aviso: null,
            temporizador: null,

            init: function () {
                var self = this;
                this.temporizador = setInterval(function () {
                    if (document.visibilityState === 'visible') {
                        self.refrescar();
                    }
                }, INTERVALO_MS);
            },

            destroy: function () {
                clearInterval(this.temporizador);
            },

            fila: function (asiento) {
                return asiento.charCodeAt(0) - 64;
            },

            zonaDe: function (asiento) {
                var fila = this.fila(asiento);
                return this.zonas.find(function (z) { return fila >= z.filaInicial && fila <= z.filaFinal; });
            },

            esVendido: function (asiento) {
                return this.vendidos.indexOf(asiento) >= 0;
            },

            esSeleccionado: function (asiento) {
                return this.seleccion.indexOf(asiento) >= 0;
            },

            alternar: function (asiento) {
                if (this.esVendido(asiento) || !this.admiteVentas) {
                    return;
                }

                var indice = this.seleccion.indexOf(asiento);
                if (indice >= 0) {
                    this.seleccion.splice(indice, 1);
                } else {
                    this.seleccion.push(asiento);
                }
            },

            ordenados: function () {
                var self = this;
                return this.seleccion.slice().sort(function (a, b) {
                    return self.fila(a) - self.fila(b) || parseInt(a.split('-')[1], 10) - parseInt(b.split('-')[1], 10);
                });
            },

            total: function () {
                var self = this;
                return this.seleccion.reduce(function (suma, asiento) { return suma + self.zonaDe(asiento).precio; }, 0);
            },

            colones: function (monto) {
                return '₡' + String(monto).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
            },

            etiqueta: function (asiento) {
                var zona = this.zonaDe(asiento);
                var partes = asiento.split('-');
                var estado = this.esVendido(asiento) ? 'vendido' : this.esSeleccionado(asiento) ? 'seleccionado' : 'disponible';
                return 'Fila ' + partes[0] + ', asiento ' + partes[1] + ', zona ' + zona.nombre + ', ' + this.colones(zona.precio) + ', ' + estado;
            },

            refrescar: function () {
                var self = this;
                return fetch(config.urlDisponibilidad, { headers: { 'Accept': 'application/json' }, cache: 'no-store' })
                    .then(function (respuesta) {
                        if (!respuesta.ok) {
                            throw new Error('HTTP ' + respuesta.status);
                        }
                        return respuesta.json();
                    })
                    .then(function (datos) {
                        self.vendidos = datos.vendidos;
                        self.admiteVentas = datos.admiteVentas;
                        self.mensaje = datos.mensaje;
                        var perdidos = self.seleccion.filter(function (a) { return self.esVendido(a); });
                        if (perdidos.length > 0) {
                            self.seleccion = self.seleccion.filter(function (a) { return !self.esVendido(a); });
                            self.aviso = perdidos.length === 1
                                ? 'El asiento ' + perdidos[0] + ' acaba de venderse'
                                : 'Los asientos ' + perdidos.join(', ') + ' acaban de venderse';
                        }
                    })
                    .catch(function () {
                        // Sin red: se conserva el último estado y se reintenta en el siguiente ciclo.
                    });
            }
        };
    });
});
