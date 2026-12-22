import csv,collections as C,sys
rows=list(csv.DictReader(open('mitglieder.csv',encoding='utf-8'),delimiter=';'))
mods="Ablauf Saison Spiel Kader Transfer Finanzen Wettbewerbe Nationalmannschaft Statistik Originalstand Spielstand Zufall".split()
import re
g=C.OrderedDict()
for r in rows:
    n=r['Mitglied']; art=r['Art']
    if art=='erzeugt': n='(vom Compiler erzeugt)'
    elif art=='Zugriffsmethode': n=re.sub('^(get|set|init|add|remove)_','',n)
    k=(r['Modul'],r['Datei'],r['Typ'],n)
    e=g.setdefault(k,dict(art=None,sicht=None,typ='',z='nein',n=0,li=0,ls=0,s=0,a=0,m=set(),ui=0,to=0,te=0))
    e['n']+=1
    prio={'Zustandsfeld':0,'Feld':1}.get(art,3 if art=='Zugriffsmethode' else 2)
    if e['art'] is None or prio<e['p']:
        e['art']='Eigenschaft' if art=='Zugriffsmethode' else art; e['p']=prio; e['sicht']=r['Sichtbarkeit']; e['typ']=r['Feldtyp']
    for a,b in(('li','innen'),('ls','fremd_liest'),('s','fremd_schreibt'),('a','fremd_ruft'),('ui','UI'),('to','Tools'),('te','Tests')): e[a]+=int(r[b])
    e['m']|=set(filter(None,r['fremde_Module'].split('+')))
out=open(sys.argv[1],'w',encoding='utf-8',newline='\n')
out.write('Modul;Datei;Typ;Mitglied;Art;Sichtbarkeit;Feldtyp;Anzahl;innen;fremd_liest;fremd_schreibt;fremd_ruft;fremde_Module;UI;Tools;Tests\n')
t=0
for (m,d,ty,n),e in g.items():
    t+=e['n']; out.write(';'.join(map(str,(m,d,ty,n,e['art'],e['sicht'],e['typ'],e['n'],e['li'],e['ls'],e['s'],e['a'],'+'.join(x for x in mods if x in e['m']),e['ui'],e['to'],e['te'])))+'\n')
out.write('–;–;(Compilertypen ohne Namensraum);(vom Compiler erzeugt);erzeugt;–;;158;0;0;0;0;;0;0;0\n'); t+=158
print(len(g)+1,'Zeilen, Summe Anzahl',t)
