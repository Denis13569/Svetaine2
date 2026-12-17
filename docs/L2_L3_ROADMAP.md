# Pradinis L2 ir L3 planas

Šis dokumentas yra istorinis. Dabartinę projekto būseną ir paleidimo instrukcijas rasite [README](../README.md).

## L2 – JWT autorizacija

1. Pridėti users, park_memberships, refresh_tokens lenteles ir EF Core migracijas.
2. Saugiai maišyti slaptažodžius; realizuoti register / login / logout / refresh.
3. Trumpai galiojantis pasirašytas JWT turi turėti naudotojo ID ir rolę.
4. Refresh token turi būti atšaukiamas; laikyti tik jo maišą duomenų bazėje.
5. Trys rolės: administrator, manager, technician.
6. Tikrinti rolę ir konkretų parkų priskyrimą, nepasitikėti vien ID URL adrese.
7. Postman papildyti 401, 403 ir neteisėto prieigos bandymo testais.

## L3 – React + TypeScript ir Azure

1. Atskirame frontend kataloge: Vite + React + TypeScript.
2. Prisijungimo / registracijos bei sesijos atnaujinimo sąsajos.
3. Trijų esybių CRUD formos, filtravimas, puslapiavimas, modaliai langai.
4. Bent keturi skirtingi įvesties elementai, SVG ikonėlės, vaizdai, header/footer.
5. CSS animacijos, nestandartinis šriftas, responsive breakpoint ir mobilus meniu.
6. Azure talpinimas: React frontend, ASP.NET Core API ir valdoma MySQL.
7. Galutinei ataskaitai: UML diegimo diagrama, trys wireframe, OpenAPI naudojimo pavyzdžiai.

L1 REST adresai ir pagrindinė modelių grandinė turi išlikti stabilūs.
