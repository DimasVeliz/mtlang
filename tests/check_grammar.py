from pathlib import Path
import re, collections
p=Path(__file__).resolve().parents[1] / 'specification' / 'grammar.ebnf'
s=re.sub(r'\(\*.*?\*\)', '',p.read_text(), flags=re.S)
pattern=r'''\s*(?:"[^"]*"|'[^']*'|\?[^?]*\?|[A-Z_][A-Z_0-9]*|[=;|()\[\]{}])'''
tokens=[]
i=0
while i<len(s):
 if not s[i:].strip(): break
 m=re.match(pattern,s[i:],flags=re.S)
 if not m: raise ValueError(f'Unexpected at {s[i:i+100]!r}')
 tokens.append(m.group().strip()); i+=m.end()
i=0
def read_expr(end):
 global i
 alts=[[]]
 while tokens[i] not in end:
  t=tokens[i];i+=1
  if t=='|':alts.append([]);continue
  if t in ('(', '[', '{'):
   closer={'(':')','[':']','{':'}'}[t]
   node=read_expr({closer}); assert tokens[i]==closer; i+=1
   alts[-1].append(({'(':'group','[':'opt','{':'rep'}[t],node))
  elif t[0] in ('"', "'", '?'):alts[-1].append(('term',t[1:-1].strip() if t.startswith('?') else t[1:-1]))
  else: alts[-1].append(('ref',t))
 return alts
rules={}
while i<len(tokens):
 name=tokens[i];i+=1;assert tokens[i]=='=';i+=1
 assert name not in rules, name
 rules[name]=read_expr({';'});assert tokens[i]==';';i+=1
def refs(node):
 for seq in node:
  for kind,val in seq:
   if kind=='ref':yield val
   elif kind!='term':yield from refs(val)
missing=set().union(*(set(refs(n)) for n in rules.values()))-rules.keys()
reach={'UNIT'}
while True:
 new=reach|{x for r in reach for x in refs(rules[r])}
 if new==reach:break
 reach=new
prod=set()
def productive(n):
 return any(all(k=='term' or k in ('opt','rep') or (v in prod if k=='ref' else productive(v)) for k,v in seq) for seq in n)
while True:
 new={r for r,n in rules.items() if productive(n)}
 if new==prod:break
 prod=new
nullable=set()
def null(n):
 return any(all(k in ('opt','rep') or (v in nullable if k=='ref' else k=='group' and null(v)) for k,v in seq) for seq in n)
while True:
 new={r for r,n in rules.items() if null(n)}
 if new==nullable:break
 nullable=new
bad_reps=[]
def inspect(r,n):
 for seq in n:
  for k,v in seq:
   if k=='rep' and null(v):bad_reps.append(r)
   if k in ('rep','group','opt'):inspect(r,v)
for r,n in rules.items():inspect(r,n)
# left-corner graph; detects direct or indirect left recursion without expanding EBNF.
def lefts(n):
 out=set()
 for seq in n:
  for k,v in seq:
   if k=='ref':out.add(v)
   elif k!='term':out |= lefts(v)
   if not (k in ('opt','rep') or k=='ref' and v in nullable or k=='group' and null(v)):break
 return out
graph={r:lefts(n) for r,n in rules.items()}
rec=set()
for r in graph:
 seen=set();todo=list(graph[r])
 while todo:
  x=todo.pop()
  if x==r:rec.add(r);break
  if x not in seen:seen.add(x);todo.extend(graph[x])
print('rules',len(rules),'undefined',sorted(missing),'unproductive',sorted(rules.keys()-prod),'unreachable',sorted(rules.keys()-reach),'nullable repetition',bad_reps,'left recursion',sorted(rec))
# Convert EBNF syntax into basic CFG (lexical tokens treated as atomic).
lexical={'IDENTIFIER','NUM_LIT','CHAR_LIT','STRING_SYMBOL','FSTRING_SYMBOL','EOF'}
cfg=collections.defaultdict(list); ct=0
def lower(n):
 global ct
 out=[]
 for seq in n:
  rhs=[]
  for k,v in seq:
   if k=='ref':rhs.append(v)
   elif k=='term':rhs.append(('t',v))
   else:
    ct+=1; h=f'@{ct}'
    cfg[h].extend(lower(v))
    if k=='opt':cfg[h].append(())
    if k=='rep':cfg[h]=[x+(h,) for x in cfg[h]]+[()]
    rhs.append(h)
  out.append(tuple(rhs))
 return out
for r,n in rules.items():
 if r in lexical:cfg[r].append((('t',r),))
 else:cfg[r].extend(lower(n))
def recognises(seq,start='UNIT',return_chart=False):
 N=len(seq); chart=[set() for _ in range(N+1)]; chart[0].add(('@START',(start,),0,0))
 for j in range(N+1):
  changed=True
  while changed:
   changed=False
   for lhs,rhs,k,origin in list(chart[j]):
    if k==len(rhs):
     for a,b,c,d in list(chart[origin]):
      if c<len(b) and b[c]==lhs:
       state=(a,b,c+1,d)
       if state not in chart[j]:chart[j].add(state);changed=True
    elif isinstance(rhs[k],str):
     for prod in cfg[rhs[k]]:
      state=(rhs[k],prod,0,j)
      if state not in chart[j]:chart[j].add(state);changed=True
    elif j<N and rhs[k]==('t',seq[j]):
     chart[j+1].add((lhs,rhs,k+1,origin))
 if return_chart:return chart
 return ('@START',(start,),1,0) in chart[N]
kw=set('package import class interface enum public private static instance abstract sealed virtual override constructor this base new block void cast is throw try catch finally indexer get set if elif else while for foreach in break continue return true false null'.split())
def tok(src):
 raw=re.findall(r'::|->|\+=|-=|\*=|/=|%=|==|!=|<=|>=|&&|\|\||[A-Za-z_][A-Za-z_0-9]*|[0-9]+|[^\s]',src)
 return [('IDENTIFIER' if x not in kw else x) if re.fullmatch(r'[A-Za-z_][A-Za-z_0-9]*',x) else 'NUM_LIT' if x.isdigit() else x for x in raw]
tests=[
('unit','package example; class Program {}',1),
('unit','package p; public sealed class Person {}',1),
('unit','package p; sealed class Box<T> : Base, IFoo<T> {}',1),
('unit','package p; private sealed class A {}',1),
('unit','package p; abstract sealed class A {}',0),
('unit','package p; sealed abstract class A {}',0),
('unit','package p; sealed interface I {}',0),
('unit','package p; sealed enum E { A }',0),
('unit','package p; class A { public sealed Int f() -> 1; }',0),
('unit','package p; class sealed {}',0),
('unit','package p; sealed class A : Base {}',1),
('unit','package example; import system.io.*; public abstract class Program : Base, IFoo<Int> {}',1),
('unit','package example; public enum Color { Red, Green }',1),
('unit','package example; interface Marker {}',1),
('unit','class Program {}',0),
('unit','import system.io.*; package example; class Program {}',0),
('unit','package example; class A {} class B {}',0),
('unit','package example; class A {} x',0),
('unit','package example; enum E {}',0),
('unit','package example; enum E { A, }',0),
('unit','package example; class A { public static Int count = 0; private Int x; }',1),
('unit','package example; class A { public constructor A(Int n) : base::new(n) { this.x = n; } }',1),
('unit','package p; class A { public Int f(Int a) -> a+1; }',1),
('unit','package p; abstract class A { public abstract Int f(); }',1),
('unit','package p; class A { public indexer Int[Int i] { get { return i; } set(value) { this.x = value; } } }',1),
('expr','Map::new<List<Int>,String>()',1),
('expr','Map<List<Int>,String>::new()',0),
('expr','List::new<Int>',1),
('expr','List.convert<Int,String>()',1),
('expr','Math.sqrt(25)',1),
('expr','Math::sqrt',1),
('expr','person.getName()',1),
('expr','person::getName',1),
('expr','this::getName',1),
('expr','this::convert<String>',1),
('unit','package p; class A { public Function<Int> getFunction() { return this::getValue; } }',1),
('expr','this.field::getName',0),
('expr','getPerson()::getName',0),
('expr','this::new()',0),
('stmt','Function<Double,Double> fn=Math::sqrt;',1),
('stmt','fn(25);',1),
('expr','List<Int>::convert<String>()',0),
('expr','list.convert<String>()',1),
('expr','list::convert<String>',1),
('expr','Counter<Int>.count',1),
('expr','Box<Int>::cast(obj)',1),
('expr','Box<Int>::is(obj)',1),
('expr','pkg.Map::new<List<Int>,String>()',1),
('expr','Converter.convert<String,Int>(5)',1),
('expr','Container<Int>.getDefault()',1),
('expr','Converter::convert<String,Int>',1),
('expr','getFunction()(5)',1),
('expr','block::new(3,5)',1),
('expr','Int::cast(x)',1),
('expr','Person::is(obj)',1),
('expr','new Person()',0),
('expr','a + b * c',1),
('expr','a < b < c',0),
('expr','a ^ b',0),
('expr','a ? b : c ? d : e',1),
('expr','a != null && a.age >= 18',1),
('expr','array[1:5:2]',1),
('expr','array[: : -1]',1),
('expr','array[(person::getName)]',1),
('expr','(Int x) -> x+1',1),
('expr','(x,y) -> x+y',1),
('expr','[1,2,[3,4]]',1),
('expr','[1,2,]',0),
('stmt','for (Int i=0; i<10; i+=1) {}',1),
('stmt','for (;;) {}',0),
('stmt','while (true) { break; }',1),
('stmt','foreach (Person p in people) {}',1),
('stmt','foreach (p in people) {}',1),
('stmt','foreach (x in condition ? listA : listB) {}',1),
('stmt','foreach (x in (condition ? listA : listB)) {}',1),
('stmt','foreach (Char ch in first+second) {}',1),
('stmt','foreach (x in [1,2,3]) {}',1),
('stmt','if (a) {} elif (b) {} else {}',1),
('stmt','if (a) {} else if (b) {}',0),
('stmt','if (a) f();',0),
('stmt','try {} catch (Exception e) {} finally {}',1),
('stmt','try {} finally {}',1),
('stmt','try {}',0),
('stmt','throw e;',1),
('stmt','throw;',0),
('stmt','x+=5;',1),
('stmt','x+ =5;',0),
('stmt','this.x=5;',1),
('stmt','getPeople()[0]=person;',1),
('stmt','getFunction()(5);',1),
('stmt','person.age;',0),
('stmt','x=5',0)
]
starts={'unit':'UNIT','expr':'CPT_STM','stmt':'GSTM'}
ok=0
for typ,src,want in tests:
 seq=tok(src)+(['EOF'] if typ=='unit' else [])
 got=recognises(seq,starts[typ])
 if got==bool(want):ok+=1
 else:print('FAIL',typ,src,got,want)
print('syntax examples',ok,'/',len(tests),'passed; tokenized subset, not production lexer')
assert ok==len(tests)
assert not missing and not (rules.keys()-prod) and not bad_reps and not rec
# Specific witness: both segmentation choices accepted (as explicitly prioritised in review).
for seq in [['IDENTIFIER','[','IDENTIFIER','::','IDENTIFIER',']'], ['IDENTIFIER','[','IDENTIFIER',':',':','IDENTIFIER',']']]:
 print('slice token interpretation',seq,recognises(seq,'CPT_STM'))
from functools import lru_cache

def parse_trees(seq, start):
 chart=recognises(seq,start,True)
 complete=collections.defaultdict(set)
 for j,states in enumerate(chart):
  for lhs,rhs,k,i in states:
   if k==len(rhs):complete[lhs,i,j].add(rhs)
 ends=collections.defaultdict(set)
 for sym,i,j in complete:ends[sym,i].add(j)
 @lru_cache(None)
 def unpack(rhs,i,j):
  if not rhs:return ((),) if i==j else ()
  sym,*rest=rhs;rest=tuple(rest); result=[]
  if isinstance(sym,tuple):
   if i<j and seq[i]==sym[1]:
    result=[ (('TOKEN',i,i+1,()),)+q for q in unpack(rest,i+1,j) ]
  else:
   for k in sorted(ends[sym,i]):
    if k>j:continue
    for q in unpack(rest,k,j):
     for t in trees(sym,i,k):result.append((t,)+q)
  return tuple(result)
 @lru_cache(None)
 def trees(sym,i,j):
  return tuple((sym,i,j,ch) for rhs in complete[sym,i,j] for ch in unpack(rhs,i,j))
 return trees(start,0,len(seq))

def nodes(t,name):
 if t[0]==name:yield t
 for child in t[3]:yield from nodes(child,name)

def flat(t):
 for child in t[3]:
  if child[0].startswith('@'):yield from flat(child)
  else:yield child

def direct_reference_invocation(t,seq,kind):
 for n in list(nodes(t,'ECALL_STM'))+list(nodes(t,'CALL_STM'))+list(nodes(t,'EIDENTIFIER_CHAIN')):
  children=list(flat(n))
  if not children or children[0][0]!='PRIMARY' or len(children)<2:continue
  primary=children[0]
  suffix=children[1]
  if not (suffix[0]=='INVOCATION' or suffix[0]=='POSTFIX' and any(nodes(suffix,'INVOCATION'))):continue
  for lam in nodes(primary,kind):
   before=seq[primary[1]:lam[1]]
   after=seq[lam[2]:primary[2]]
   if len(before)==len(after) and all(x=='(' for x in before) and all(x==')' for x in after):return True
 return False

def contextual_filters(trees,seq):
 # H1: generic type primary must be followed by dot.
 trees=[t for t in trees if all(n[2]<len(seq) and seq[n[2]]=='.' for n in nodes(t,'GENERIC_TYPE_REF'))]
 # H2 & H4: longest completed function reference or lambda at each starting point.
 # This test harness models the agreed priority, not the future parser implementation.
 for kind in ('FN_PTR','CTOR_REF','ANMS_FUNC'):
  end_by_start={}
  for t in trees:
   for n in nodes(t,kind):end_by_start[n[1]]=max(n[2],end_by_start.get(n[1],-1))
  trees=[t for t in trees if all(n[2]==end_by_start[n[1]] for n in nodes(t,kind))]
 # A reference may carry one type list, never a second list on the immediate call.
 def extra_args(t):
  for n in list(nodes(t,'ECALL_STM'))+list(nodes(t,'CALL_STM')):
   ch=list(flat(n))
   if len(ch)<2 or ch[0][0]!='PRIMARY':continue
   primary=ch[0]; following=ch[1]
   if not any(nodes(following,'INVOCATION')):continue
   for refkind in ('FN_PTR','CTOR_REF'):
    for ref in nodes(primary,refkind):
     before=seq[primary[1]:ref[1]]; after=seq[ref[2]:primary[2]]
     if len(before)==len(after) and all(x=='(' for x in before) and all(x==')' for x in after):
      if any(nodes(following,'RG_SPEC')) and seq[following[1]]=='<':return True
  return False
 trees=[t for t in trees if not direct_reference_invocation(t,seq,'ANMS_FUNC') and not direct_reference_invocation(t,seq,'FN_PTR') and not extra_args(t)]
 return trees

targeted=[
 ('expr','f<Int>(x)',True,'H1'),
 ('expr','Container<Int>.getDefault()',True,'H1'),
 ('expr','Container<Int>',False,'H1'),
 ('expr','Converter::convert<String,Int>(25)',False,'H2'),
 ('expr','Converter.convert<String,Int>(25)',True,'H2'),
 ('expr','Converter::convert<String,Int>',True,'H2'),
 ('expr','Int[]::new(10)',False,'H3'),
 ('expr','Map::new<List<Int>,String>()',True,'H3'),
 ('expr','Map<List<Int>,String>::new()',False,'H5'),
 ('expr','List::new<Int>',True,'H5'),
 ('expr','List::new<Int>()',True,'H5'),
 ('expr','List.convert<Int,String>()',True,'H5'),
 ('expr','List::convert<Int,String>()',False,'H6'),
 ('expr','List::convert<Int,String>',True,'H5'),
 ('expr','List<Int>::convert<String>()',False,'H5'),
 ('expr','List::new<Int><String>()',False,'H5'),
 ('expr','List::convert<Int><String>()',False,'H5'),
 ('expr','(List::new<Int>)<String>()',False,'H5'),
 ('expr','list.convert<String>()',True,'H5'),
 ('expr','list::convert<String>',True,'H5'),
 ('expr','Counter<Int>.count',True,'H5'),
 ('expr','Box<Int>::cast(obj)',True,'H5'),
 ('expr','Box<Int>::is(obj)',True,'H5'),
 ('expr','pkg.Map::new<List<Int>,String>()',True,'H5'),
 ('stmt','Int[] numbers=block::new(10);',True,'H3'),
 ('stmt','Int[][] matrix=block::new(3,5);',True,'H3'),
 ('expr','(x)->x+1',True,'H4'),
 ('stmt','Function<Int,Int> fn=(x)->x+1;',True,'H4'),
 ('stmt','numbers.map((x)->x+1);',True,'H4'),
 ('expr','((Int x)->x+1)(5)',False,'H4'),
 ('expr','getFunction()(5)',True,'H4'),
 ('expr','Math.sqrt(25)',True,'H6'),
 ('expr','Math::sqrt',True,'H6'),
 ('expr','Math::sqrt(25)',False,'H6'),
 ('stmt','Math::sqrt(25);',False,'H6'),
 ('expr','(Math::sqrt)(25)',False,'H6'),
 ('expr','person.getName()',True,'H6'),
 ('expr','person::getName',True,'H6'),
 ('expr','person::getName()',False,'H6'),
 ('stmt','Function<Double,Double> fn=Math::sqrt;',True,'H6'),
 ('stmt','fn(25);',True,'H6'),
 ('stmt','Math::sqrt(25).value=5;',False,'H6'),
 ('expr','Person::new()',True,'H6'),
 ('expr','this::getName',True,'H7'),
 ('expr','this::convert<String>',True,'H7'),
 ('expr','this::getName()',False,'H7'),
 ('expr','(this::getName)()',False,'H7'),
 ('expr','this.field::getName',False,'H7'),
 ('expr','getPerson()::getName',False,'H7'),
 ('expr','this::new()',False,'H7'),
]
passed=0
for typ,src,want,tag in targeted:
 seq=tok(src); trees=parse_trees(seq,starts[typ]); filtered=contextual_filters(trees,seq)
 # all selected positive specimens should now have a unique syntactic derivation
 okay=(len(filtered)==1 if want else len(filtered)==0);passed+=okay
 print(f'{tag}: {src}: raw={len(trees)}, after={len(filtered)}, {"PASS" if okay else "FAIL"}')
 if okay and want and tag=='H4':
  for n in nodes(filtered[0],'ANMS_FUNC'):print('  lambda tokens:',seq[n[1]:n[2]])
 if okay and want and tag=='H2':
  for n in nodes(filtered[0],'FN_PTR'):print('  ref tokens:',seq[n[1]:n[2]])
print('targeted contextual cases',passed,'/',len(targeted))
assert passed==len(targeted)

# Coherence review: targeted lexical segmentation witnesses, not a production lexer.
# At each :: in these index specimens consider the raw token and two COLON.
# If a viable interpretation is a SLICE, prefer it over an FN_PTR interpretation.
from itertools import product
slice_cases=[
 ('numbers[::-1]','slice'),
 ('numbers[::2]','slice'),
 ('numbers[start::step]','slice'),
 ('numbers[1::2]','slice'),
 ('numbers[::]','slice'),
 ('numbers[1:4]','slice'),
 ('numbers[(person::getName)]','reference'),
]
slice_passed=0
for src,want in slice_cases:
 seq=tok(src); alternatives=[]
 for choices in product((False,True),repeat=seq.count('::')):
  flags=iter(choices); candidate=[]
  for t in seq:
   candidate.extend((':',':') if t=='::' and next(flags) else (t,))
  for tree in contextual_filters(parse_trees(candidate,'CPT_STM'),candidate):
   kind='slice' if any(nodes(tree,'SLICE')) else 'reference' if any(nodes(tree,'FN_PTR')) else 'other'
   alternatives.append(kind)
 selected='slice' if 'slice' in alternatives else 'reference' if 'reference' in alternatives else 'none'
 ok=selected==want;slice_passed+=ok
 print(f'slice segmentation: {src}: candidates={alternatives}, preferred={selected}, {"PASS" if ok else "FAIL"}')
print('slice segmentation cases',slice_passed,'/',len(slice_cases))
assert slice_passed==len(slice_cases)
