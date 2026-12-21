#!/usr/bin/env bash
# Azure Ubuntu 24.04 makinesinde bir kez çalıştırılır: Docker, takas alanı, depo.
# Kullanım: curl ile değil, depoyu klonladıktan sonra: bash deploy/azure/kurulum.sh
set -euo pipefail

# 1) Docker
if ! command -v docker >/dev/null; then
  sudo apt-get update
  sudo apt-get install -y ca-certificates curl
  sudo install -m 0755 -d /etc/apt/keyrings
  sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $(. /etc/os-release && echo $VERSION_CODENAME) stable" \
    | sudo tee /etc/apt/sources.list.d/docker.list >/dev/null
  sudo apt-get update
  sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
  sudo usermod -aG docker "$USER"
fi

# 2) 4 GB takas alanı (model yüklenirken bellek taşmasın)
if [ ! -f /swapfile ]; then
  sudo fallocate -l 4G /swapfile && sudo chmod 600 /swapfile && sudo mkswap /swapfile && sudo swapon /swapfile
  echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab >/dev/null
fi

# 3) Model klasörü (bilgisayardan scp ile kopyalanacak)
sudo mkdir -p /opt/asisteer/modeller
sudo chown -R "$USER" /opt/asisteer

echo "Hazır. Sonraki adımlar AZURE_KURULUM.md'de (model kopyalama, .env, docker compose up)."
echo "Docker grubunun geçerli olması için bir kez çıkıp yeniden bağlan (exit, sonra ssh)."
