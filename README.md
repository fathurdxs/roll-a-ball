# Roll-a-Ball (Unity Learn)

Project hasil mengikuti tutorial [Roll-a-Ball – Unity Learn](https://learn.unity.com/course/roll-a-ball), dibuat dengan **Unity 6000.3.23f1**.

## Isi tutorial yang dikerjakan
1. Setup game: Ground, Player (bola) dengan material.
2. Gerak Player memakai **Input System** (`PlayerInput` + `OnMove`) dan `Rigidbody.AddForce`.
3. Kamera mengikuti Player (`CameraController`, offset di `LateUpdate`).
4. Play area: 4 dinding + rintangan.
5. Collectible: prefab `PickUp` berputar (`Rotator`), 12 buah.
6. Deteksi tabrakan (trigger, tag `PickUp`) dan skor.
7. UI TextMeshPro: `Count: x` dan teks `You Win!`.
8. Enemy dengan **NavMesh** (`NavMeshSurface` + `NavMeshAgent`) yang mengejar Player → `You Lose!`.
9. Build game (Windows).

## Modifikasi sendiri: Lompat & Restart
- **Space** (gamepad: A) → bola melompat (hanya saat menyentuh tanah, cek dengan raycast).
- **R** (gamepad: Start) → restart level kapan saja, termasuk setelah menang/kalah.
- Jatuh dari arena (y < -10) → level otomatis diulang.
- Teks bantuan kontrol di pojok kiri bawah.

## Fitur QoL tambahan
- **Timer + Best Time** – waktu bermain tampil di pojok kanan atas. Saat menang, waktu disimpan
  sebagai rekor (PlayerPrefs) jika lebih cepat, dan muncul tulisan "REKOR BARU!".
- **Toon shading** – shader custom `Assets/Shaders/Toon.shader` (Built-in RP):
  pencahayaan bertingkat (cel shading), specular tajam, rim light, outline hitam,
  dan mode *box outline* agar outline kubus tidak bolong di sudut.

## Kontrol
| Tombol | Aksi |
|---|---|
| WASD / Panah | Gerak |
| Space | Lompat |
| R | Restart |

## Cara menjalankan
Buka folder ini di Unity Hub (Unity 6000.3.x), buka `Assets/Scenes/MiniGame.unity`, lalu tekan Play.
