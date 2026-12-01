# Fundoo on K3s

This folder deploys PostgreSQL, Kafka, and the four Fundoo services to a K3s cluster. Jenkins builds the application images and pushes them to Docker Hub; K3s pulls those images when Kubernetes schedules the Pods. K3s does not build the application images.

## Install K3s on an Ubuntu VM

Choose a stable VM IP and make sure the VM can reach Docker Hub. From the VM console, run:

```bash
VM_IP=<your-vm-ip>
curl -sfL https://get.k3s.io | sudo env INSTALL_K3S_EXEC="server --tls-san ${VM_IP}" sh -
sudo systemctl enable --now k3s
```

Set up kubectl for your login user. These commands use the VM's local API endpoint, so do not replace `127.0.0.1` here:

```bash
unset KUBECONFIG
mkdir -p "$HOME/.kube"
sudo cp /etc/rancher/k3s/k3s.yaml "$HOME/.kube/config"
sudo chown "$(id -u):$(id -g)" "$HOME/.kube/config"
chmod 600 "$HOME/.kube/config"
kubectl --kubeconfig="$HOME/.kube/config" get nodes
```

If the VM uses a firewall, allow TCP 6443 from the Jenkins host and TCP 30080 from clients. Use bridged networking or suitable VM port forwarding so the Jenkins container can reach `${VM_IP}:6443`.

## Deploy the Fundoo workloads

Copy or clone this project onto the VM, then run:

```bash
cd FundooMicroservice/k8s
chmod +x deploy-vm.sh
./deploy-vm.sh
```

The script creates the `fundoo` namespace and generates a PostgreSQL password and JWT signing key in a Kubernetes Secret if one does not already exist. It does not print those values. The PostgreSQL PVC uses K3s' `local-path` storage class.

If the Docker Hub repositories are private, provide a Docker Hub username and a read-capable access token in the VM shell before deploying:

```bash
export DOCKERHUB_USERNAME=<docker-hub-user>
export DOCKERHUB_TOKEN=<docker-hub-read-token>
./deploy-vm.sh
```

For public repositories, no pull secret is needed. Open the gateway at `http://<VM_IP>:30080` after the application Pods are Ready.

## Connect Jenkins to the VM

Jenkins already has `kubectl` installed and reads `/var/jenkins_home/.kube/config`. Copy the VM's kubeconfig to the Windows host, keep its certificate data intact, and set its API server to `https://<VM_IP>:6443`. Then replace the Jenkins container's config:

```powershell
docker cp .\k3s-vm.yaml jenkins:/var/jenkins_home/.kube/config
docker exec jenkins chmod 600 /var/jenkins_home/.kube/config
docker exec jenkins kubectl --kubeconfig=/var/jenkins_home/.kube/config get nodes
```

The Jenkins Docker Hub credential ID must be `docker-hub-creds` and its token must allow pushing (Read & Write). The pipeline applies this folder's Kustomize resources, tags the Deployments with the build number, and waits for rollouts.

## Add a worker node

On the server VM, get the node token with `sudo cat /var/lib/rancher/k3s/server/node-token`. On a Linux worker VM, join it with:

```bash
curl -sfL https://get.k3s.io | sudo env K3S_URL=https://<SERVER_IP>:6443 K3S_TOKEN=<NODE_TOKEN> sh -
```

The worker must be able to reach the server on TCP 6443 and the K3s node ports. Kubernetes will pull the Deployment images on whichever node it schedules each Pod. To see Pods move to a new worker, use multiple replicas or reschedule a Pod; a single replica is not duplicated automatically.

## Current app database note

The repository contains no full initial PostgreSQL schema/migration set or automatic database migration step. This setup creates empty `fundoo_user` and `fundoo_notes` databases. The services can connect to PostgreSQL, but database-backed endpoints need the application's schema initialized before they can operate fully. SMTP settings are optional here; email delivery needs the appropriate `EmailSettings` values to be supplied as Kubernetes Secrets.