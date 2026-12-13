# PKHeX Android

Port de [PKHeX](https://github.com/kwsch/PKHeX) a Android.
Reutiliza `PKHeX.Core` sin cambios y reemplaza la UI WinForms por Avalonia.

Licencia: GPLv3 (igual que PKHeX). Atribución: kwsch y colaboradores de PKHeX.

## Estructura
- `src/PKHeX.App` — UI compartida (Avalonia, net10.0)
- `src/PKHeX.App.Android` — proyecto Android (APK)
- `external/PKHeX` — PKHeX original (se clona solo en Actions; local: ver abajo)

## Compilar localmente
```
git clone --depth 1 https://github.com/kwsch/PKHeX external/PKHeX
dotnet workload install android
dotnet publish src/PKHeX.App.Android -c Release -f net10.0-android
```

## Compilar con GitHub Actions
Sube el repo y ejecuta el workflow **Build APK**. El APK queda en Artifacts.

## Hitos
1. [x] Abrir save y listar cajas (solo lectura)
2. [x] Editor de Pokémon (especie, apodo, nivel, objeto, movimientos, IVs/EVs) + guardar
3. [x] Objetos (poner, llenar y vaciar bolsas), entrenador (OT, dinero)
4. [~] Eventos: cargar .wc*/.pgf/.pgt/.pcd e inyectar (álbum experimental o Pokémon en caja)
   Banderas: editor de event/system flags y work + comparar contra un save de referencia y recuperar banderas perdidas
5. [ ] Legalidad, Showdown, QR, shiny, naturaleza, habilidad, cintas, party, batch editor, database
