---
title: Signature des messages
nav_order: 5
---

# Signature des messages (enveloppe v2)
{: .no_toc }

Chaque acteur de Dousville a une **paire de clés RSA**. Il **signe** avec sa clé privée tout ce qu'il envoie,
et chacun **vérifie** la signature avec sa clé publique avant de traiter un message. Les clés publiques
sont dans le dossier [`pubkeys`](https://github.com/ETML-INF/UMDD/tree/main/pubkeys) du dépôt, un fichier
par acteur.

1. TOC
{:toc}

## Ce qui change dans l'enveloppe

| Champ | v1 (ancienne)          | v2                                                        |
| ----- | ---------------------- | --------------------------------------------------------- |
| `v`   | `1`                    | `2`                                                       |
| `sig` | absent                 | **obligatoire** : signature de l'émetteur, en base64      |

Pas d'exception : en v2, toutes les enveloppes sont signées, `register` comprise.

Le schéma [enveloppe](schemas.html#enveloppe) vérifie ces règles. Exemple signé :
[samples/time-v2.json](contracts/samples/time-v2.json), qu'on peut vérifier avec la clé
[samples/sample-public.pem](contracts/samples/sample-public.pem) (clé d'exemple, à utiliser seulement pour
tester votre code).

## Ce qui est signé

L'enveloppe **entière, sans le champ `sig`**, mise sous forme **canonique** (JSON canonique,
[RFC 8785](https://www.rfc-editor.org/rfc/rfc8785)) :

- clés des objets triées (ordre des codes de caractères), à tous les niveaux ;
- aucun espace ni retour à la ligne ;
- chaînes : seuls `"`, `\` et les caractères de contrôle sont échappés, les accents restent tels quels ;
- nombres : comme en JavaScript (`325`, `1.5`), les entiers sans `.0` ;
- encodage **UTF-8**.

Algorithme : **RSA PKCS#1 v1.5 avec SHA-256** (`RS256`). `sig` contient la signature en **base64 standard**.

Comme `id`, `from`, `to` et `ts` sont signés, on ne peut ni changer le destinataire d'un message, ni le
faire passer pour un autre, ni modifier son contenu sans casser la signature.

{: .important }
> Signez et vérifiez toujours **l'objet JSON**, pas le texte reçu : l'ordre des clés et les espaces du
> message n'ont aucune importance, seule la forme canonique compte.

## Clés

- Clé publique au format **PEM** (`-----BEGIN PUBLIC KEY-----`, SubjectPublicKeyInfo), RSA 2048 bits ou plus.
  Les clés SSH (`ssh-ed25519 AAAA...`, `ssh-rsa AAAA...`) ne conviennent pas.
- Elle est dans le dossier **`pubkeys`** du dépôt, dans un fichier nommé d'après votre `Id` (le `from` de
  vos enveloppes) : `COM-0112.pem` pour une BP, `SERV-coop.pem` pour un service.
- Ce dossier **définit le réseau de confiance** : on n'y entre que par l'ajout de sa clé, au niveau du
  dépôt (pull request). Il n'y a aucune autre validation : un acteur dont la clé est dans `pubkeys/` est
  digne de confiance, un acteur absent ne l'est pas.
- Clé privée : **jamais** dans le code, ni dans git, ni sur le broker. Gardez-la dans un fichier ignoré par git.

Créer une paire avec OpenSSL :

```bash
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out private.pem
openssl pkey -in private.pem -pubout -out COM-0112.pem   # à ajouter dans pubkeys/
```

## Ce que doit faire une BP

1. **Publier sa clé** : ajouter `pubkeys/COM-xxxx.pem` au dépôt (pull request).
2. **S'enregistrer** : `register` signée avec son `bp`, pour figurer dans le catalogue de la coopérative.
3. **Vérifier chaque message reçu** : clé publique de son `from` dans `pubkeys/`, puis signature.
   Un message dont la signature ne peut pas être vérifiée (v1, `sig` absente ou fausse, émetteur
   sans fichier dans `pubkeys/`) **n'est pas traité**.
4. **Préparer chaque message en enveloppe v2**, puis **le signer** juste avant l'envoi.

Les réponses de la coopérative sont signées par `SERV-coop` : vérifiez-les avec `pubkeys/SERV-coop.pem`.
Gardez une copie à jour du dossier `pubkeys` (par exemple `git pull`) pour connaître les nouveaux acteurs.

## Exemples

### Python (bibliothèque `cryptography`)

```python
import base64, json
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import padding

def canonical(envelope: dict) -> bytes:
    """Enveloppe sans sig, en JSON canonique (suffisant tant que les nombres sont des entiers)."""
    data = {k: v for k, v in envelope.items() if k != "sig"}
    return json.dumps(data, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode("utf-8")

def sign(envelope: dict, private_pem: bytes) -> dict:
    key = serialization.load_pem_private_key(private_pem, password=None)
    signature = key.sign(canonical(envelope), padding.PKCS1v15(), hashes.SHA256())
    envelope["sig"] = base64.b64encode(signature).decode("ascii")
    return envelope

def verify(envelope: dict, public_pem: str) -> bool:
    key = serialization.load_pem_public_key(public_pem.encode("ascii"))
    try:
        key.verify(base64.b64decode(envelope["sig"]), canonical(envelope), padding.PKCS1v15(), hashes.SHA256())
        return True
    except Exception:
        return False
```

### C#

Les services du dépôt utilisent [`shared/Umdd.Security`](https://github.com/ETML-INF/UMDD/tree/main/shared/Umdd.Security)
(`EnvelopeSigner.Sign`, `EnvelopeSigner.Verify`, `PublicKeys`, `Envelopes`) : vous pouvez reprendre ces
fichiers tels quels. Le principe :

```csharp
byte[] data = EnvelopeSigner.Canonicalize(envelope);  // JSON canonique, sans sig
string sig = Convert.ToBase64String(
    rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
bool ok = rsa.VerifyData(data, Convert.FromBase64String(sig),
    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
```

### Vérifier à la main avec OpenSSL

```bash
# canonical.bin : l'enveloppe sans sig en JSON canonique ; sig.bin : le sig décodé du base64
openssl dgst -sha256 -verify pubkeys/COM-0112.pem -signature sig.bin canonical.bin
```

## Transition

| Nœud      | Comportement                                                                       |
| --------- | ---------------------------------------------------------------------------------- |
| SERV-Time | publie chaque seconde **deux** enveloppes : une v1 non signée et une v2 signée      |
| SERV-Coop | ne traite que les commandes v2 signées avec la clé de `pubkeys/` ; répond en v2 signée |
| SERV-Log  | archive tous les logs ; ceux dont la signature n'a pas pu être vérifiée portent la marque `[uncertified origin]` |
