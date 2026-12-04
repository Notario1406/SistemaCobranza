# Copias de seguridad

## Cómo funcionan

- Las hace la **PC principal** (la que tiene la base de datos):
  - Cada 4 horas mientras el programa está abierto.
  - Al cerrar el programa, si la última copia tiene más de una hora.
- Se guardan en `C:\ProgramData\SistemaCobranza\Copias`, con nombres como `Cobranza_2026-12-04_183000.bak`.
- Se borran solas las copias de más de 30 días. El número de días se puede cambiar en Configuración. Siempre quedan al menos las 5 copias más nuevas.
- **Carpeta extra (recomendado):** en *Configuración → Copias de seguridad → Elegir…* se puede indicar un pendrive, un disco externo o una carpeta de OneDrive. Cada copia se copia también ahí. Así los datos no se pierden si se rompe el disco de la PC.
- Si una copia falla, aparece un aviso en rojo en la barra de abajo y en Configuración. También queda anotado en Auditoría.
- Desde cualquier PC se puede hacer una copia en el momento con *Hacer copia de seguridad ahora*.

## Cómo recuperar los datos desde una copia

> Hacer esto reemplaza **todos** los datos actuales por los de la copia. Lo cargado después de esa copia se pierde.

1. Cerrar el Sistema de Cobranzas en **todas** las PCs.
2. En la PC principal, elegir la copia en `C:\ProgramData\SistemaCobranza\Copias`. Normalmente es la más nueva.
3. Abrir *Símbolo del sistema* como administrador. Para eso, buscar "cmd", hacer clic derecho y elegir *Ejecutar como administrador*.
4. Ejecutar este comando, cambiando el nombre del archivo por el de la copia elegida:

   ```
   sqlcmd -S .\SQLEXPRESS -E -C -Q "ALTER DATABASE Cobranza SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE Cobranza FROM DISK = N'C:\ProgramData\SistemaCobranza\Copias\Cobranza_2026-12-04_183000.bak' WITH REPLACE; ALTER DATABASE Cobranza SET MULTI_USER"
   ```

5. Abrir el programa y revisar que los datos estén bien.

Para comprobar que un archivo de copia está sano sin restaurar nada:

```
sqlcmd -S .\SQLEXPRESS -E -C -Q "RESTORE VERIFYONLY FROM DISK = N'C:\ProgramData\SistemaCobranza\Copias\Cobranza_2026-12-04_183000.bak' WITH CHECKSUM"
```

Tiene que responder: `The backup set on file 1 is valid.`
