import os,hashlib
for root in ['Game','V05','V08','V09/Archive_S1','V09/Archive_S2','V09/Archive_S25','V09/Archive_S26']:
 for d,ds,fs in os.walk(root):
  ds.sort()
  for f in sorted(fs):
   p=os.path.join(d,f)
   h=hashlib.sha256()
   if os.path.islink(p):h.update(os.readlink(p).encode())
   else:
    with open(p,'rb') as s:
     for b in iter(lambda:s.read(1048576),b''):h.update(b)
   print(h.hexdigest(),p)
