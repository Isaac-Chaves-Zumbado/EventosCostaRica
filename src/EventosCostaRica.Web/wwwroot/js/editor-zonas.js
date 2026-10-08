// Editor de distribución y zonas de un evento (spec 003, research R2).
// La validación definitiva la hace el dominio en el servidor; aquí solo se ayuda al administrador.
document.addEventListener('alpine:init', function () {
    var colores = ['bg-primary', 'bg-secondary', 'bg-accent', 'bg-info'];

    Alpine.data('editorZonas', function (inicial) {
        return {
            filas: inicial.filas,
            asientos: inicial.asientos,
            zonas: inicial.zonas.length > 0 ? inicial.zonas : [{ id: null, nombre: 'General', filaInicial: 1, filaFinal: inicial.filas, precio: 10000 }],

            listaFilas: function () {
                var total = Math.min(Math.max(this.filas || 1, 1), 10);
                return Array.from({ length: total }, function (_, i) { return i + 1; });
            },

            letra: function (fila) {
                return String.fromCharCode(64 + fila);
            },

            agregar: function () {
                if (this.zonas.length < 4) {
                    this.zonas.push({ id: null, nombre: '', filaInicial: this.filas, filaFinal: this.filas, precio: 10000 });
                }
            },

            quitar: function (indice) {
                if (this.zonas.length > 1) {
                    this.zonas.splice(indice, 1);
                }
            },

            zonaDeFila: function (fila) {
                return this.zonas.findIndex(function (z) { return fila >= z.filaInicial && fila <= z.filaFinal; });
            },

            colorFila: function (fila) {
                var indice = this.zonaDeFila(fila);
                return indice < 0 ? 'bg-base-300 opacity-40' : colores[indice % colores.length];
            },

            problema: function () {
                for (var fila = 1; fila <= this.filas; fila++) {
                    var dentro = this.zonas.filter(function (z) { return fila >= z.filaInicial && fila <= z.filaFinal; });
                    if (dentro.length === 0) {
                        return 'La fila ' + this.letra(fila) + ' no pertenece a ninguna zona';
                    }
                    if (dentro.length > 1) {
                        return 'Las zonas ' + dentro[0].nombre + ' y ' + dentro[1].nombre + ' se traslapan';
                    }
                }
                return '';
            }
        };
    });
});
