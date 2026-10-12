from pathlib import Path
p=Path('Assets/FarmingIsland/Scripts/Island/IslandManager.cs')
before=p.read_bytes()
backup=Path('tmp/currency-load-before/IslandManager.cs')
backup.parent.mkdir(parents=True,exist_ok=True)
assert not backup.exists()
backup.write_bytes(before)
newline='\r\n' if b'\r\n' in before else '\n'
s=before.decode('utf-8-sig').replace('\r\n','\n')
start=s.index('        private void LoadGameData()')
end=s.index('        private void ApplyIslandUnlockProgress()',start)
block=s[start:end]
assert block.endswith('        }\n\n')
block=block[:-len('        }\n\n')]+'''            // HUD listeners can subscribe before asynchronous progress restoration.
            OnCoinChanged?.Invoke(data.Coin);
            OnDiamondsChanged?.Invoke(data.Diamonds);
        }

'''
s=s[:start]+block+s[end:]
encoded=s.replace('\n',newline).encode('utf-8')
if before.startswith(b'\xef\xbb\xbf'): encoded=b'\xef\xbb\xbf'+encoded
p.write_bytes(encoded)
print('Restored currency values now notify existing HUD listeners without changing balances.')
