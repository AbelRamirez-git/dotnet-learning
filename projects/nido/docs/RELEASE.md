# Distribución y checklist de versión 2.0

Estado: candidata a distribución. Las 52 pruebas y compilaciones Debug de v1.7 fueron validadas localmente; repetir tras el cambio de versión. La verificación criptográfica y la ejecución Android Release son controles distintos.

## Preparación

- [ ] Exportar respaldo JSON de datos reales y guardarlo externamente.
- [ ] Ejecutar `dotnet test Nido.Tests/Nido.Tests.csproj -c Release`.
- [ ] Compilar y probar Windows.
- [ ] Construir Android Release APK, no AAB, con clave privada local.
- [ ] Verificar `apksigner verify --verbose --print-certs` y huella SHA-256 del archivo.
- [ ] Confirmar que identificador de aplicación y número de versión son correctos.

## Validación real Android

- [ ] Instalar APK en un dispositivo autorizado; abrir, cerrar y volver a abrir.
- [ ] Crear, editar, completar y repetir tareas.
- [ ] Comprobar historial, calendario, plano, cronómetro y estadísticas.
- [ ] Exportar y restaurar datos ficticios; confirmar identificadores y asociaciones.
- [ ] Verificar tema claro/oscuro, teclado y pantallas estrechas.
- [ ] Conceder y revocar permiso de notificaciones; probar aviso inmediato y programado.
- [ ] Probar tras reiniciar, con pantalla bloqueada y con ahorro de batería; las alarmas pueden retrasarse.
- [ ] Verificar actualización con el mismo certificado y un número de compilación superior.

No declarar versión estable antes de completar los controles anteriores. Para Google Play se requiere AAB y cumplir sus requisitos vigentes; esta entrega está orientada a instalación directa, no a publicación en tienda.

## Firma

Conservar la clave PKCS12 y contraseña fuera del repositorio. Guardar copia cifrada en un lugar seguro. Para futuras actualizaciones reutilizar el certificado. No compartir contraseñas ni registros detallados que puedan incluir secretos. El certificado público y el SHA-256 del APK sí se pueden compartir cuando corresponda.

Se eligió inicialmente deshabilitar AOT y trimming en Android Release para priorizar compatibilidad y recursos de compilación; puede aumentar el tamaño del APK y afectar el arranque. Medir antes de optimizar.

## Repositorio

Crear inicialmente un repositorio privado. Confirmar que el plano, imágenes, respaldos, bases de datos y claves reales no aparecen en archivos ni historial Git. La copia generada tiene un plano de demostración. El APK construido desde el proyecto personal contiene el plano personal: no adjuntarlo a un Release público. Para una demostración pública, compilar la copia de portafolio con un perfil e identidad de firma separados si se desea distribuirla.

Revisar `git status`, `git diff --cached` y archivos binarios antes de hacer commit. CI solo prueba código; no firma ni publica APK. Revisar la ejecución en Actions antes de afirmar que CI pasó. Elegir licencia solo cuando el autor lo decida.

## Referencias

- https://learn.microsoft.com/dotnet/maui/android/deployment/publish-cli?view=net-maui-10.0
- https://developer.android.com/tools/apksigner
- https://docs.github.com/actions/tutorials/build-and-test-code/net
